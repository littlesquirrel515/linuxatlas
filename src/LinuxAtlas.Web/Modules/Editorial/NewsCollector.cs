using LinuxAtlas.Infrastructure;
using LinuxAtlas.Modules.Monitoring;
using LinuxAtlas.Modules.Identity;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace LinuxAtlas.Modules.Editorial;

public sealed partial class NewsCollector(Database db,SafeHttpFetcher fetcher,ILogger<NewsCollector> logger)
{
    public async Task<object> CollectDueAsync(bool force,CancellationToken token)
    {
        var rows=await db.Json("SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT id,name,feed_url AS \"feedUrl\",etag,last_modified AS \"lastModified\",cadence_minutes AS \"cadenceMinutes\" FROM linuxatlas.news_sources WHERE enabled AND (@force OR next_check_at<=now()) ORDER BY next_check_at LIMIT 8)x",("force",force));
        var checkedCount=0;var imported=0;var failed=0;
        foreach(var source in rows.EnumerateArray())
        {
            var id=source.GetProperty("id").GetGuid();var cadence=source.GetProperty("cadenceMinutes").GetInt32();
            try
            {
                var result=await fetcher.GetAsync(source.GetProperty("feedUrl").GetString()!,source.GetProperty("etag").GetString()??"",source.GetProperty("lastModified").GetString()??"",token);checkedCount++;
                if(result.NotModified){await State(id,cadence,"unchanged","",result.ETag,result.LastModified);continue;}
                var document=XDocument.Parse(Encoding.UTF8.GetString(result.Content),LoadOptions.PreserveWhitespace);
                var entries=document.Descendants().Where(x=>x.Name.LocalName is "item" or "entry").Take(50);
                var added=0;
                foreach(var entry in entries)
                {
                    string Value(params string[] names)=>entry.Elements().FirstOrDefault(x=>names.Contains(x.Name.LocalName,StringComparer.OrdinalIgnoreCase))?.Value.Trim()??"";
                    var title=Trim(Value("title"),300);var link=entry.Elements().FirstOrDefault(x=>x.Name.LocalName=="link")?.Attribute("href")?.Value??Value("link");
                    if(string.IsNullOrWhiteSpace(title)||!Uri.TryCreate(link,UriKind.Absolute,out var uri)||uri.Scheme!="https")continue;
                    var external=Trim(Value("guid","id"),500);if(string.IsNullOrEmpty(external))external=Trim(link,500);
                    var summary=Trim(WebUtility.HtmlDecode(Html().Replace(Value("description","summary","content")," ")),1200);
                    DateTimeOffset? published=null;if(DateTimeOffset.TryParse(Value("pubDate","published","updated"),out var parsed))published=parsed;
                    var count=await db.Execute("INSERT INTO linuxatlas.news_candidates(id,source_id,external_id,title,summary,url,author,published_at) VALUES(@id,@source,@external,@title,@summary,@url,@author,@published) ON CONFLICT(source_id,external_id) DO NOTHING",("id",Guid.CreateVersion7()),("source",id),("external",external),("title",title),("summary",summary),("url",link),("author",Trim(Value("author","creator"),160)),("published",published));added+=count;
                }
                imported+=added;await State(id,cadence,added>0?"imported":"unchanged","",result.ETag,result.LastModified);
            }
            catch(Exception error){failed++;logger.LogWarning("News collection failed for {Source}: {Message}",source.GetProperty("name").GetString(),error.Message);await State(id,cadence,"failed",Trim(error.Message,500),"","");}
        }
        return new{checkedSources=checkedCount,newCandidates=imported,failedSources=failed};
    }
    async Task State(Guid id,int cadence,string status,string error,string etag,string modified)=>await db.Execute("UPDATE linuxatlas.news_sources SET last_checked_at=now(),next_check_at=now()+make_interval(mins=>@cadence),last_status=@status,last_error=@error,etag=CASE WHEN @etag='' THEN etag ELSE @etag END,last_modified=CASE WHEN @modified='' THEN last_modified ELSE @modified END,updated_at=now() WHERE id=@id",("cadence",cadence),("status",status),("error",error),("etag",etag),("modified",modified),("id",id));
    static string Trim(string value,int length){value=WhiteSpace().Replace(value," ").Trim();return value.Length<=length?value:value[..length];}
    public static string Slug(string title,string url)=>"news-"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(title+"|"+url))).ToLowerInvariant()[..16];
    [GeneratedRegex("<[^>]+>")]private static partial Regex Html();
    [GeneratedRegex(@"\s+")]private static partial Regex WhiteSpace();
}

public sealed class NewsCollectionWorker(IServiceProvider services,IConfiguration config,ILogger<NewsCollectionWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        if(!config.GetValue("NewsCollection:Enabled",true))return;
        await Task.Delay(TimeSpan.FromSeconds(45),token);
        while(!token.IsCancellationRequested){try{await services.GetRequiredService<NewsCollector>().CollectDueAsync(false,token);}catch(Exception e){logger.LogError(e,"News collection cycle failed");}await Task.Delay(TimeSpan.FromMinutes(10),token);}
    }
}

public static class NewsCollectorEndpoints
{
    public static void MapNewsCollector(this WebApplication app)
    {
        var admin=app.MapGroup("/api/v1/admin/news-collector").RequireAuthorization("admin");
        admin.MapGet("/sources",async(Database db)=>Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT id,name,feed_url AS \"feedUrl\",website_url AS \"websiteUrl\",language,enabled,cadence_minutes AS \"cadenceMinutes\",last_checked_at AS \"lastCheckedAt\",next_check_at AS \"nextCheckAt\",last_status AS \"lastStatus\",last_error AS \"lastError\" FROM linuxatlas.news_sources ORDER BY name)x")));
        admin.MapGet("/candidates",async(Database db,string? status)=>Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT c.id,c.title,c.summary,c.url,c.author,c.published_at AS \"publishedAt\",c.status,s.name AS \"sourceName\" FROM linuxatlas.news_candidates c JOIN linuxatlas.news_sources s ON s.id=c.source_id WHERE c.status=@status ORDER BY c.published_at DESC NULLS LAST,c.created_at DESC LIMIT 100)x",("status",status is "rejected" or "imported"?status:"pending"))));
        admin.MapPost("/collect",async(NewsCollector collector,CancellationToken token)=>Results.Ok(await collector.CollectDueAsync(true,token)));
        admin.MapPost("/candidates/{id:guid}/import",async(Guid id,Database db,EditorialStore store,HttpContext h)=>{
            var row=await db.Json("SELECT jsonb_build_object('title',c.title,'summary',c.summary,'url',c.url,'publishedAt',c.published_at,'sourceName',s.name)::text FROM linuxatlas.news_candidates c JOIN linuxatlas.news_sources s ON s.id=c.source_id WHERE c.id=@id AND c.status='pending'",("id",id));if(row.ValueKind==JsonValueKind.Null)return Results.NotFound();
            var title=row.GetProperty("title").GetString()!;var url=row.GetProperty("url").GetString()!;var summary=row.GetProperty("summary").GetString()??"";if(string.IsNullOrWhiteSpace(summary))summary="来自官方项目或 Linux 媒体的资讯候选，导入后请补写中文导读并核对原文。";
            var contentId=await store.Save(new("news",NewsCollector.Slug(title,url),title,summary,"> 自动采集的候选内容。发布前请阅读原文、核对事实并撰写自己的简短导读。\n\n"+summary,"自动采集",url,row.GetProperty("sourceName").GetString(),row.TryGetProperty("publishedAt",out var p)&&p.ValueKind!=JsonValueKind.Null?p.GetDateTimeOffset():null,[],null,"draft"),null,0,Auth.Actor(h));
            await db.Execute("UPDATE linuxatlas.news_candidates SET status='imported',content_id=@content,reviewed_at=now() WHERE id=@id",("content",(object)contentId),("id",id));return Results.Ok(new{contentId});
        });
        admin.MapPost("/candidates/{id:guid}/reject",async(Guid id,Database db)=>{var n=await db.Execute("UPDATE linuxatlas.news_candidates SET status='rejected',reviewed_at=now() WHERE id=@id AND status='pending'",("id",id));return n==0?Results.NotFound():Results.NoContent();});
    }
}
