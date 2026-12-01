using System.Text.Json;
using Npgsql;

namespace LinuxAtlas.Modules.Editorial;

public static class MediaSeeder
{
    public static async Task Run(NpgsqlDataSource source, string folder)
    {
        await using var conn = await source.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await using var setup = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(67291602)", conn, tx);
        await setup.ExecuteNonQueryAsync();
        await using var actorQuery = new NpgsqlCommand(
            "SELECT id FROM linuxatlas.admins ORDER BY created_at LIMIT 1", conn, tx);
        var actor = (Guid?)await actorQuery.ExecuteScalarAsync()
            ?? throw new InvalidOperationException("Create an administrator first.");
        var count = await Fill(conn, tx, folder, actor);
        await tx.CommitAsync();
        Console.WriteLine($"Added verified media to {count} existing profiles or desktop galleries.");
    }

    internal static async Task<int> Fill(NpgsqlConnection conn, NpgsqlTransaction tx, string folder, Guid actor)
    {
        var count = 0;
        async Task<int> Apply(string sql, string slug, string screenshots, string action, string icon = "", string previousScreenshots = "[]")
        {
            await using var command = new NpgsqlCommand(sql, conn, tx);
            command.Parameters.AddWithValue("slug", slug);
            command.Parameters.AddWithValue("screenshots", screenshots);
            command.Parameters.AddWithValue("previous", previousScreenshots);
            command.Parameters.AddWithValue("icon", icon);
            command.Parameters.AddWithValue("action", action);
            command.Parameters.AddWithValue("id", Guid.CreateVersion7());
            command.Parameters.AddWithValue("actor", actor);
            return await command.ExecuteNonQueryAsync();
        }

        using var desktops = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(folder, "desktop-gallery-baseline.json")));
        foreach (var desktop in desktops.RootElement.EnumerateObject())
        {
            const string sql = """
                WITH changed AS (
                    UPDATE linuxatlas.contents
                    SET screenshots=CAST(@screenshots AS jsonb),revision=revision+1,updated_at=now()
                    WHERE kind='desktop' AND slug=@slug AND screenshots='[]'::jsonb
                    RETURNING id
                )
                INSERT INTO linuxatlas.audit_logs(id,actor_id,action,entity_id)
                SELECT @id,@actor,@action,id FROM changed
                """;
            count += await Apply(sql, desktop.Name, desktop.Value.GetRawText(), "seed.desktop.media");
        }

        using var apps = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(folder, "app-visual-additions.json")));
        foreach (var app in apps.RootElement.EnumerateArray())
        {
            const string sql = """
                WITH target AS (
                    SELECT id FROM linuxatlas.applications WHERE slug=@slug AND status='published' FOR UPDATE
                ), screenshots_added AS (
                    UPDATE linuxatlas.application_metadata m SET screenshots=CAST(@screenshots AS jsonb)
                    FROM target t WHERE m.application_id=t.id AND (
                        m.screenshots='[]'::jsonb OR m.screenshots=CAST(@previous AS jsonb)
                    ) AND CAST(@screenshots AS jsonb)<>'[]'::jsonb RETURNING m.application_id
                ), changed AS (
                    UPDATE linuxatlas.applications a
                    SET icon_url=COALESCE(NULLIF(a.icon_url,''),@icon),revision=revision+1,updated_at=now()
                    FROM target t WHERE a.id=t.id AND (
                        (@icon<>'' AND COALESCE(a.icon_url,'')='')
                        OR a.id IN (SELECT application_id FROM screenshots_added)
                    ) RETURNING a.id
                )
                INSERT INTO linuxatlas.audit_logs(id,actor_id,action,entity_id)
                SELECT @id,@actor,@action,id FROM changed
                """;
            var slug = app.GetProperty("slug").GetString()!;
            var screenshots = app.TryGetProperty("screenshots", out var images) ? images.GetRawText() : "[]";
            var icon = app.TryGetProperty("iconUrl", out var asset) ? asset.GetString()! : "";
            var previous = app.TryGetProperty("previousScreenshots", out var old) ? old.GetRawText() : "[]";
            count += await Apply(sql, slug, screenshots, "seed.application.media", icon, previous);
        }

        return count;
    }
}
