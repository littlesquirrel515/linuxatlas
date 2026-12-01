using Npgsql;
using System.Text.Json;
namespace LinuxAtlas.Modules.Editorial;

public static class ContentSeeder
{
    public static async Task Run(NpgsqlDataSource source,string folder,bool applicationsOnly=false)
    {
        await using var conn=await source.OpenConnectionAsync();await using var tx=await conn.BeginTransactionAsync();
        async Task<object?> Sql(string sql,params (string,object?)[] args){await using var c=new NpgsqlCommand(sql,conn,tx);foreach(var(n,v)in args)c.Parameters.AddWithValue(n,v??DBNull.Value);return await c.ExecuteScalarAsync();}
        await Sql("SELECT pg_advisory_xact_lock(67291602)");
        var actor=await Sql("SELECT id FROM linuxatlas.admins ORDER BY created_at LIMIT 1") ?? throw new InvalidOperationException("Create an administrator first.");
        var categories=new Dictionary<string,(string Zh,string En)>{{"web",("浏览器与上网","Web & Browsers")},{"office",("办公与文档","Office & Documents")},{"productivity",("笔记与效率","Productivity & Notes")},{"utilities",("实用工具","Utilities")},{"graphics",("图形与摄影","Graphics & Photography")},{"multimedia",("音频与视频","Audio & Video")},{"development",("开发工具","Developer Tools")},{"games",("游戏与兼容工具","Games & Compatibility")},{"network",("下载与文件传输","Downloads & File Transfer")},{"communication",("邮件与通信","Email & Communication")},{"security",("密码与安全","Privacy & Security")},{"system",("系统与备份","System & Backup")},{"education",("教育与阅读","Education & Reading")},{"science",("科学与工程","Science & Engineering")},{"ai",("AI 与智能体","AI & Agents")}};
        if(!applicationsOnly)
        {
            foreach(var(slug,names)in categories){var id=Guid.CreateVersion7();var actual=await Sql("INSERT INTO linuxatlas.categories(id,name,slug) VALUES(@id,@name,@slug) ON CONFLICT(slug) DO UPDATE SET name=EXCLUDED.name RETURNING id",("id",id),("name",names.Zh),("slug",slug));await Sql("INSERT INTO linuxatlas.category_translations(category_id,locale,name) VALUES(@id,'en',@name) ON CONFLICT(category_id,locale) DO UPDATE SET name=EXCLUDED.name",("id",actual),("name",names.En));}
            await Sql("DELETE FROM linuxatlas.categories c WHERE c.slug='health' AND NOT EXISTS(SELECT 1 FROM linuxatlas.application_categories ac WHERE ac.category_id=c.id)");
        }
        int apps=0,contents=0;
        foreach(var appFile in Directory.GetFiles(folder,"applications*.json").Where(x=>!Path.GetFileName(x).StartsWith("application-translations")))
        {var data=JsonDocument.Parse(await File.ReadAllTextAsync(appFile));foreach(var a in data.RootElement.EnumerateArray())
        {
            string S(string key)=>a.GetProperty(key).GetString()??"";
            var id=Guid.CreateVersion7();
            var inserted=await Sql("INSERT INTO linuxatlas.applications(id,name,slug,summary,description,website_url,icon_url,license,status) VALUES(@id,@name,@slug,@summary,@body,@url,@icon,@license,'published') ON CONFLICT(slug) DO NOTHING RETURNING id",("id",id),("name",S("name")),("slug",S("slug")),("summary",S("summary")),("body",S("description")),("url",S("websiteUrl")),("icon",S("iconUrl")),("license",S("license")));
            if(inserted is null)continue;
            apps++;
            await Sql("INSERT INTO linuxatlas.application_categories(application_id,category_id) SELECT @id,id FROM linuxatlas.categories WHERE slug=@cat",("id",id),("cat",S("category")));
            int sort=0;
            foreach(var channel in a.GetProperty("channels").EnumerateArray())
            {
                string C(string key)=>channel.GetProperty(key).GetString()??"";
                await Sql("INSERT INTO linuxatlas.channels(id,application_id,name,package_type,version,source_url,install_command,sort_order) VALUES(@id,@app,@name,@type,@version,@url,@command,@sort)",("id",Guid.CreateVersion7()),("app",id),("name",C("name")),("type",C("packageType")),("version",C("version")),("url",C("sourceUrl")),("command",C("installCommand")),("sort",sort++));
            }
            var m=a.GetProperty("metadata");
            var support=m.TryGetProperty("supportLevel",out var sl)?sl.GetString():"native";var notes=m.TryGetProperty("platformNotes",out var pn)?pn.GetRawText():"{}";
            await Sql("INSERT INTO linuxatlas.application_metadata(application_id,source_url,checked_at,developer,screenshots,license_detail,support_level,platform_notes) VALUES(@id,@source,@checked,@developer,CAST(@screenshots AS jsonb),@license,@support,CAST(@notes AS jsonb))",("id",id),("source",m.GetProperty("sourceUrl").GetString()),("checked",m.GetProperty("checkedAt").GetDateTimeOffset().ToUniversalTime()),("developer",m.GetProperty("developer").GetString()),("screenshots",m.GetProperty("screenshots").GetRawText()),("license",m.GetProperty("licenseDetail").GetString()),("support",support),("notes",notes));
            await Sql("INSERT INTO linuxatlas.audit_logs(id,actor_id,action,entity_id) VALUES(@id,@actor,'seed.application',@entity)",("id",Guid.CreateVersion7()),("actor",actor),("entity",id));
        }}
        var translationConflict=applicationsOnly?"DO NOTHING":"DO UPDATE SET name=EXCLUDED.name,summary=EXCLUDED.summary,description=EXCLUDED.description";
        foreach(var translationsPath in Directory.GetFiles(folder,"application-translations*.json")){var translations=JsonDocument.Parse(await File.ReadAllTextAsync(translationsPath));foreach(var t in translations.RootElement.EnumerateArray()){string S(string k)=>t.GetProperty(k).GetString()??"";await Sql($"INSERT INTO linuxatlas.application_translations(application_id,locale,name,summary,description) SELECT id,'en',@name,@summary,@body FROM linuxatlas.applications WHERE slug=@slug ON CONFLICT(application_id,locale) {translationConflict}",("slug",S("slug")),("name",S("name")),("summary",S("summary")),("body",S("description")));}}
        var releases=await SeedReviewedReleases(folder,conn,tx,(Guid)actor);
        if(applicationsOnly)
        {
            await tx.CommitAsync();
            Console.WriteLine($"Catalogue seed completed: {apps} applications and {releases} reviewed release channels added.");
            return;
        }
        foreach(var contentFile in Directory.GetFiles(folder,"contents*.json").Where(x=>!x.EndsWith("content-translations.json")))
        {var docs=JsonDocument.Parse(await File.ReadAllTextAsync(contentFile));foreach(var a in docs.RootElement.EnumerateArray())
        {
            string S(string key)=>a.GetProperty(key).GetString()??"";
            object? related=null;
            if(a.TryGetProperty("relatedSlug",out var slug))related=await Sql("SELECT id FROM linuxatlas.applications WHERE slug=@slug",("slug",slug.GetString()));
            var date=a.GetProperty("sourcePublishedAt");var id=Guid.CreateVersion7();
            var kind=S("kind");
            var screenshots=kind!="desktop"&&a.TryGetProperty("screenshots",out var images)?images.GetRawText():"[]";
            var result=await Sql("INSERT INTO linuxatlas.contents(id,kind,slug,title,summary,body,topic,source_url,source_name,source_published_at,links,screenshots,related_application_id,status,published_at) VALUES(@id,@kind,@slug,@title,@summary,@body,@topic,@source,@sourceName,@date,CAST(@links AS jsonb),CAST(@screenshots AS jsonb),@related,'published',now()) ON CONFLICT(kind,slug) DO NOTHING RETURNING id",("id",id),("kind",kind),("slug",S("slug")),("title",S("title")),("summary",S("summary")),("body",S("body")),("topic",S("topic")),("source",S("sourceUrl")),("sourceName",S("sourceName")),("date",date.ValueKind==JsonValueKind.Null?null:date.GetDateTimeOffset().ToUniversalTime()),("links",a.GetProperty("links").GetRawText()),("screenshots",screenshots),("related",related));
            if(result is null)continue;contents++;
            await Sql("INSERT INTO linuxatlas.audit_logs(id,actor_id,action,entity_id) VALUES(@id,@actor,'seed.content',@entity)",("id",Guid.CreateVersion7()),("actor",actor),("entity",id));
        }}
        foreach(var contentTranslationsPath in Directory.GetFiles(folder,"content-translations*.json")){var translations=JsonDocument.Parse(await File.ReadAllTextAsync(contentTranslationsPath));foreach(var t in translations.RootElement.EnumerateArray()){string S(string k)=>t.GetProperty(k).GetString()??"";await Sql("INSERT INTO linuxatlas.content_translations(content_id,locale,title,summary,body,topic,links) SELECT id,'en',@title,@summary,@body,@topic,CAST(@links AS jsonb) FROM linuxatlas.contents WHERE kind=@kind AND slug=@slug ON CONFLICT(content_id,locale) DO UPDATE SET title=EXCLUDED.title,summary=EXCLUDED.summary,body=EXCLUDED.body,topic=EXCLUDED.topic,links=EXCLUDED.links",("kind",S("kind")),("slug",S("slug")),("title",S("title")),("summary",S("summary")),("body",S("body")),("topic",S("topic")),("links",t.GetProperty("links").GetRawText()));}}
        var distroPath=Path.Combine(folder,"distro-overrides.json");if(File.Exists(distroPath)){var distros=JsonDocument.Parse(await File.ReadAllTextAsync(distroPath));foreach(var d in distros.RootElement.EnumerateArray())
        {
            string D(JsonElement x,string k)=>x.GetProperty(k).GetString()??"";var slug=D(d,"slug");var zh=d.GetProperty("zh");var en=d.GetProperty("en");
            var entity=await Sql("UPDATE linuxatlas.contents SET title=@title,summary=@summary,body=@body,topic=@topic,links=CAST(@links AS jsonb),screenshots=CAST(@screenshots AS jsonb),updated_at=now(),revision=revision+1 WHERE kind='distro' AND slug=@slug RETURNING id",("slug",slug),("title",D(zh,"title")),("summary",D(zh,"summary")),("body",D(zh,"body")),("topic",D(zh,"topic")),("links",zh.GetProperty("links").GetRawText()),("screenshots",d.GetProperty("screenshots").GetRawText()));
            if(entity is null)continue;
            await Sql("INSERT INTO linuxatlas.content_translations(content_id,locale,title,summary,body,topic,links) VALUES(@id,'en',@title,@summary,@body,@topic,CAST(@links AS jsonb)) ON CONFLICT(content_id,locale) DO UPDATE SET title=EXCLUDED.title,summary=EXCLUDED.summary,body=EXCLUDED.body,topic=EXCLUDED.topic,links=EXCLUDED.links",("id",entity),("title",D(en,"title")),("summary",D(en,"summary")),("body",D(en,"body")),("topic",D(en,"topic")),("links",en.GetProperty("links").GetRawText()));
            await Sql("INSERT INTO linuxatlas.audit_logs(id,actor_id,action,entity_id) VALUES(@id,@actor,'seed.distro-refresh',@entity)",("id",Guid.CreateVersion7()),("actor",actor),("entity",entity));
        }}
        var mediaPath=Path.Combine(folder,"media-overrides.json");if(File.Exists(mediaPath)){var media=JsonDocument.Parse(await File.ReadAllTextAsync(mediaPath));foreach(var m in media.RootElement.EnumerateArray()){var slug=m.GetProperty("slug").GetString();var icon=m.GetProperty("iconUrl").GetString();await Sql("UPDATE linuxatlas.applications SET icon_url=@icon,updated_at=now() WHERE slug=@slug",("icon",icon),("slug",slug));await Sql("UPDATE linuxatlas.application_metadata x SET screenshots=CAST(@screenshots AS jsonb) FROM linuxatlas.applications a WHERE a.id=x.application_id AND a.slug=@slug",("screenshots",m.GetProperty("screenshots").GetRawText()),("slug",slug));}}
        var monitoringPath=Path.Combine(folder,"monitoring-sources.json");if(File.Exists(monitoringPath)){var sources=JsonDocument.Parse(await File.ReadAllTextAsync(monitoringPath));foreach(var s in sources.RootElement.EnumerateArray()){string S(string k)=>s.GetProperty(k).GetString()??"";await Sql("INSERT INTO linuxatlas.software_sources(id,application_id,source_type,url,enabled,cadence_minutes) SELECT @id,a.id,@type,@url,@enabled,@cadence FROM linuxatlas.applications a WHERE a.slug=@slug ON CONFLICT(application_id,url) DO UPDATE SET source_type=EXCLUDED.source_type,enabled=EXCLUDED.enabled,cadence_minutes=EXCLUDED.cadence_minutes,updated_at=now() RETURNING id",("id",Guid.CreateVersion7()),("slug",S("slug")),("type",S("sourceType")),("url",S("url")),("enabled",s.GetProperty("enabled").GetBoolean()),("cadence",s.GetProperty("cadenceMinutes").GetInt32()));}}
        await MediaSeeder.Fill(conn,tx,folder,(Guid)actor);
        await tx.CommitAsync();Console.WriteLine($"Seed completed: {apps} applications, {contents} content items and {releases} reviewed release channels added. Existing slugs preserved.");
    }

    static async Task<int> SeedReviewedReleases(string folder,NpgsqlConnection conn,NpgsqlTransaction tx,Guid actor)
    {
        using var releases=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(folder,"reviewed-release-channels.json")));
        var added=0;
        foreach(var release in releases.RootElement.EnumerateArray())
        {
            if(!Uri.TryCreate(release.GetProperty("url").GetString(),UriKind.Absolute,out var sourceUrl)
                || sourceUrl.Scheme!=Uri.UriSchemeHttps || sourceUrl.UserInfo.Length!=0)
                throw new InvalidDataException("Reviewed release channels require an HTTPS source URL.");
            const string sql="""
                WITH target AS (
                    SELECT a.id FROM linuxatlas.applications a
                    WHERE a.slug=@slug AND a.status='published'
                    FOR UPDATE
                ), inserted AS (
                    INSERT INTO linuxatlas.channels(id,application_id,name,package_type,version,source_url,install_command,sort_order)
                    SELECT @channel,t.id,@name,@package,@version,@url,'',-1 FROM target t
                    WHERE NOT EXISTS (
                        SELECT 1 FROM linuxatlas.channels c WHERE c.application_id=t.id AND c.source_url=@url
                    )
                    RETURNING application_id
                ), revised AS (
                    UPDATE linuxatlas.applications a SET updated_at=now(),revision=revision+1
                    FROM inserted i WHERE a.id=i.application_id RETURNING a.id
                )
                INSERT INTO linuxatlas.audit_logs(id,actor_id,action,entity_id)
                SELECT @audit,@actor,'seed.application.release',id FROM revised
                """;
            await using var command=new NpgsqlCommand(sql,conn,tx);
            foreach(var key in new[]{"slug","name","package","version","url"})
                command.Parameters.AddWithValue(key,release.GetProperty(key).GetString()!);
            command.Parameters.AddWithValue("channel",Guid.CreateVersion7());
            command.Parameters.AddWithValue("audit",Guid.CreateVersion7());
            command.Parameters.AddWithValue("actor",actor);
            added+=await command.ExecuteNonQueryAsync();
        }
        return added;
    }
}
