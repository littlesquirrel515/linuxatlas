using Npgsql;
using System.Text.Json;
using LinuxAtlas.Modules.Catalog;
namespace LinuxAtlas.Infrastructure;

public sealed class Database(NpgsqlDataSource source)
{
    public async Task<JsonElement> Json(string sql, params (string, object?)[] args)
    {
        await using var cmd=source.CreateCommand(sql);
        foreach(var (name,value) in args) cmd.Parameters.AddWithValue(name,value??DBNull.Value);
        var result=await cmd.ExecuteScalarAsync();
        return JsonSerializer.Deserialize<JsonElement>((string?)result ?? "null");
    }
    public async Task<int> Execute(string sql, params (string, object?)[] args)
    {
        await using var cmd=source.CreateCommand(sql);
        foreach(var (name,value) in args) cmd.Parameters.AddWithValue(name,value??DBNull.Value);
        return await cmd.ExecuteNonQueryAsync();
    }
    public async Task Migrate(string path)
    {
        await using var conn=await source.OpenConnectionAsync();
        await using var tx=await conn.BeginTransactionAsync();
        await using(var prepare=new NpgsqlCommand("SELECT pg_advisory_xact_lock(67291601);CREATE SCHEMA IF NOT EXISTS linuxatlas;CREATE TABLE IF NOT EXISTS linuxatlas.schema_versions(version integer PRIMARY KEY,applied_at timestamptz NOT NULL DEFAULT now());",conn,tx))await prepare.ExecuteNonQueryAsync();
        foreach(var file in Directory.GetFiles(path,"*.sql").Order())
        {
            var version=int.Parse(Path.GetFileName(file).Split('_')[0]);
            await using var check=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM linuxatlas.schema_versions WHERE version=@v)",conn,tx);check.Parameters.AddWithValue("v",version);
            if((bool)(await check.ExecuteScalarAsync())!)continue;
            await using var cmd=new NpgsqlCommand(await File.ReadAllTextAsync(file),conn,tx);await cmd.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
    }
    public async Task<Guid> Save(ApplicationInput a,Guid? id,int? revision,Guid actor)
    {
        await using var conn=await source.OpenConnectionAsync();
        await using var tx=await conn.BeginTransactionAsync();
        var key=id??Guid.CreateVersion7();
        var sql=id is null ? "INSERT INTO linuxatlas.applications(id,name,slug,summary,description,website_url,icon_url,license,status) VALUES(@id,@name,@slug,@summary,@description,@website,@icon,@license,@status)" : "UPDATE linuxatlas.applications SET name=@name,slug=@slug,summary=@summary,description=@description,website_url=@website,icon_url=@icon,license=@license,status=@status,revision=revision+1,updated_at=now() WHERE id=@id AND revision=@revision";
        await using var cmd=new NpgsqlCommand(sql,conn,tx);
        foreach(var (n,v) in new (string,object?)[]{("id",key),("name",a.Name.Trim()),("slug",a.Slug),("summary",a.Summary),("description",a.Description),("website",a.WebsiteUrl??""),("icon",a.IconUrl??""),("license",a.License??""),("status",a.Status),("revision",revision??0)})cmd.Parameters.AddWithValue(n,v!);
        if(await cmd.ExecuteNonQueryAsync()==0)throw new InvalidOperationException("软件已被修改或不存在，请刷新后重试。");
        await using(var clear=new NpgsqlCommand("DELETE FROM linuxatlas.application_categories WHERE application_id=@id; DELETE FROM linuxatlas.channels WHERE application_id=@id",conn,tx)){clear.Parameters.AddWithValue("id",key);await clear.ExecuteNonQueryAsync();}
        foreach(var cat in a.CategoryIds.Distinct())
        {await using var add=new NpgsqlCommand("INSERT INTO linuxatlas.application_categories VALUES(@id,@cat)",conn,tx);add.Parameters.AddWithValue("id",key);add.Parameters.AddWithValue("cat",cat);await add.ExecuteNonQueryAsync();}
        for(var i=0;i<a.Channels.Length;i++)
        {
            var c=a.Channels[i];await using var add=new NpgsqlCommand("INSERT INTO linuxatlas.channels VALUES(@key,@id,@name,@type,@version,@url,@command,@sort)",conn,tx);
            foreach(var (n,v) in new (string,object)[]{("key",Guid.CreateVersion7()),("id",key),("name",c.Name.Trim()),("type",c.PackageType),("version",c.Version??""),("url",c.SourceUrl),("command",c.InstallCommand??""),("sort",i)})add.Parameters.AddWithValue(n,v);
            await add.ExecuteNonQueryAsync();
        }
        await using(var clearTranslations=new NpgsqlCommand("DELETE FROM linuxatlas.application_translations WHERE application_id=@id",conn,tx)){clearTranslations.Parameters.AddWithValue("id",key);await clearTranslations.ExecuteNonQueryAsync();}
        foreach(var t in a.Translations??[])
        {await using var add=new NpgsqlCommand("INSERT INTO linuxatlas.application_translations(application_id,locale,name,summary,description) VALUES(@id,@locale,@name,@summary,@description)",conn,tx);foreach(var(n,v)in new[]{("id",(object)key),("locale",t.Locale),("name",t.Name.Trim()),("summary",t.Summary.Trim()),("description",t.Description)})add.Parameters.AddWithValue(n,v);await add.ExecuteNonQueryAsync();}
        if(a.Screenshots is not null){await using var media=new NpgsqlCommand("INSERT INTO linuxatlas.application_metadata(application_id,source_url,checked_at,developer,screenshots,license_detail) VALUES(@id,@source,now(),'',CAST(@screenshots AS jsonb),@license) ON CONFLICT(application_id) DO UPDATE SET screenshots=excluded.screenshots,checked_at=now()",conn,tx);media.Parameters.AddWithValue("id",key);media.Parameters.AddWithValue("source",a.WebsiteUrl??a.Channels.FirstOrDefault()?.SourceUrl??"");media.Parameters.AddWithValue("screenshots",JsonSerializer.Serialize(a.Screenshots));media.Parameters.AddWithValue("license",a.License??"");await media.ExecuteNonQueryAsync();}
        await using(var log=new NpgsqlCommand("INSERT INTO linuxatlas.audit_logs(id,actor_id,action,entity_id) VALUES(@id,@actor,@action,@entity)",conn,tx)){log.Parameters.AddWithValue("id",Guid.CreateVersion7());log.Parameters.AddWithValue("actor",actor);log.Parameters.AddWithValue("action",id is null?"application.create":"application.update");log.Parameters.AddWithValue("entity",key);await log.ExecuteNonQueryAsync();}
        await tx.CommitAsync();return key;
    }
    public async Task<int> Mutate(string sql, Guid actor,string action, Guid entity,params (string,object?)[] args)
    {
        await using var conn=await source.OpenConnectionAsync();await using var tx=await conn.BeginTransactionAsync();
        await using var cmd=new NpgsqlCommand(sql,conn,tx);foreach(var(n,v)in args)cmd.Parameters.AddWithValue(n,v??DBNull.Value);var count=await cmd.ExecuteNonQueryAsync();
        if(count>0){await using var log=new NpgsqlCommand("INSERT INTO linuxatlas.audit_logs(id,actor_id,action,entity_id) VALUES(@id,@actor,@action,@entity)",conn,tx);log.Parameters.AddWithValue("id",Guid.CreateVersion7());log.Parameters.AddWithValue("actor",actor);log.Parameters.AddWithValue("action",action);log.Parameters.AddWithValue("entity",entity);await log.ExecuteNonQueryAsync();}await tx.CommitAsync();return count;
    }
}
