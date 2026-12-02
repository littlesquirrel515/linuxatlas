using LinuxAtlas.Infrastructure;
using LinuxAtlas.Modules.Catalog;
using System.Text.Json;
namespace LinuxAtlas.Modules.Editorial;

public sealed record ResourceLink(string Label,string Url);
public sealed record ContentInput(string Kind,string Slug,string Title,string Summary,string Body,string Topic,string? SourceUrl,string? SourceName,DateTimeOffset? SourcePublishedAt,ResourceLink[] Links,Guid? RelatedApplicationId,string Status,string[]? Screenshots=null);
public sealed record ContentTranslationInput(string Title,string Summary,string Body,string Topic,ResourceLink[] Links);
public sealed record SiteInput(string OperatorName,string ContactEmail,string FeedbackUrl,string? WechatId,string? TelegramUrl,string? KnowledgePlanetUrl,string? KnowledgePlanetQrUrl,string? JoinSummaryZh,string? JoinSummaryEn,string? WechatFriendQrUrl=null,string? QqId=null,string? QqGroupId=null);
public sealed record FeedbackInput(string Name,string? Email,string Subject,string Message,string? Website);
public sealed record FeedbackStatus(string Status);
public sealed class EditorialStore(Database db)
{
    public const string Shape="jsonb_build_object('id',c.id,'kind',c.kind,'slug',c.slug,'title',COALESCE(ct.title,c.title),'summary',COALESCE(ct.summary,c.summary),'body',COALESCE(ct.body,c.body),'topic',COALESCE(ct.topic,c.topic),'sourceUrl',c.source_url,'sourceName',c.source_name,'sourcePublishedAt',c.source_published_at,'links',COALESCE(ct.links,c.links),'screenshots',c.screenshots,'relatedApplicationId',c.related_application_id,'relatedApplicationSlug',(SELECT a.slug FROM linuxatlas.applications a WHERE a.id=c.related_application_id AND a.status='published'),'status',c.status,'revision',c.revision,'publishedAt',c.published_at,'updatedAt',c.updated_at,'translations',CASE WHEN @admin THEN COALESCE((SELECT jsonb_agg(jsonb_build_object('locale',x.locale,'title',x.title,'summary',x.summary,'body',x.body,'topic',x.topic,'links',x.links)) FROM linuxatlas.content_translations x WHERE x.content_id=c.id),'[]'::jsonb) ELSE '[]'::jsonb END)";
    public static string? Validate(ContentInput c)
    {
        if(c.Kind is not("news" or "guide" or "page" or "distro" or "desktop") || !Validation.Slug(c.Slug) || string.IsNullOrWhiteSpace(c.Title)||c.Title.Length>200||string.IsNullOrWhiteSpace(c.Summary)||c.Summary.Length>500||string.IsNullOrWhiteSpace(c.Body)||c.Body.Length>50000 ||c.Topic is null||c.Topic.Length>60)return "请检查类型、标题、slug、摘要和正文长度。";
        if(c.Status is not("draft" or "published")||!Validation.Url(c.SourceUrl)||c.SourceName?.Length>120||c.SourcePublishedAt>DateTimeOffset.UtcNow)return "发布状态、来源网址或原文日期不正确。";
        if(c.Kind=="news"&&(string.IsNullOrWhiteSpace(c.SourceUrl)||string.IsNullOrWhiteSpace(c.SourceName)||c.SourcePublishedAt is null))return "资讯需要填写原始来源、来源名称及原文发布日期。";
        if(c.Links is null||c.Links.Length>20||c.Links.Any(l=>l is null||string.IsNullOrWhiteSpace(l.Label)||l.Label.Length>120||string.IsNullOrWhiteSpace(l.Url)||!Validation.Url(l.Url)))return "资源链接必须有标题和HTTP(S)网址，最多20项。";
        if(c.Screenshots?.Length>60||c.Screenshots?.Any(x=>string.IsNullOrWhiteSpace(x)||!Validation.AssetUrl(x))==true)return "资料图片最多60张，必须使用HTTP(S)地址或本站 /media/ 路径。";
        return null;
    }
    public Task<JsonElement> List(string kind,int page,bool admin,string? topic=null,string? requestedLanguage=null)
    {
        const string filter="c.kind=@kind AND (@admin OR c.status='published') AND (@topic='' OR c.topic=@topic)";
        var lang=Validation.Locale(requestedLanguage);return db.Json($"SELECT jsonb_build_object('items',COALESCE((SELECT jsonb_agg(item) FROM (SELECT {Shape} item FROM linuxatlas.contents c LEFT JOIN linuxatlas.content_translations ct ON ct.content_id=c.id AND ct.locale=@lang WHERE {filter} ORDER BY COALESCE(c.source_published_at,c.published_at,c.updated_at) DESC,c.id LIMIT 20 OFFSET @offset)t),'[]'::jsonb),'total',(SELECT count(*) FROM linuxatlas.contents c WHERE {filter}),'page',@page,'pageSize',20)::text",("kind",kind),("admin",admin),("lang",lang),("topic",topic??""),("page",page),("offset",(page-1)*20));
    }
    public async Task<Guid> Save(ContentInput c,Guid? id,int revision,Guid actor)
    {
        var key=id??Guid.CreateVersion7();
        var sql=id is null?"INSERT INTO linuxatlas.contents(id,kind,slug,title,summary,body,topic,source_url,source_name,source_published_at,links,screenshots,related_application_id,status,published_at) VALUES(@id,@kind,@slug,@title,@summary,@body,@topic,@source,@sourceName,@sourceDate,CAST(@links AS jsonb),CAST(@screenshots AS jsonb),@app,@status,CASE WHEN @status='published' THEN now() END)":"UPDATE linuxatlas.contents SET slug=@slug,title=@title,summary=@summary,body=@body,topic=@topic,source_url=@source,source_name=@sourceName,source_published_at=@sourceDate,links=CAST(@links AS jsonb),screenshots=CAST(@screenshots AS jsonb),related_application_id=@app,status=@status,published_at=CASE WHEN @status='published' THEN COALESCE(published_at,now()) ELSE published_at END,updated_at=now(),revision=revision+1 WHERE id=@id AND kind=@kind AND revision=@revision";
        var n=await db.Mutate(sql,actor,id is null?"content.create":"content.update",key,("id",key),("kind",c.Kind),("slug",c.Slug),("title",c.Title),("summary",c.Summary),("body",c.Body),("topic",c.Topic),("source",c.SourceUrl??""),("sourceName",c.SourceName??""),("sourceDate",c.SourcePublishedAt?.ToUniversalTime()),("links",JsonSerializer.Serialize(c.Links,new JsonSerializerOptions(JsonSerializerDefaults.Web))),("screenshots",JsonSerializer.Serialize(c.Screenshots??[])),("app",c.RelatedApplicationId),("status",c.Status),("revision",revision));
        if(n==0)throw new InvalidOperationException("Content conflict");return key;
    }
}
