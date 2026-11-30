using LinuxAtlas.Infrastructure;
using LinuxAtlas.Modules.Identity;
using System.Text.Json;

namespace LinuxAtlas.Modules.Community;

public sealed record CommunityInput(string? AuthorName, string? Title, string? Body, string? Category, string? Locale, Guid? ParentId, string? Website);
public sealed record CommunityReview(string? Status);

public static class CommunityEndpoints
{
    const string Shape = "id,parent_id AS \"parentId\",locale,category,author_name AS \"authorName\",title,body,status,revision,created_at AS \"createdAt\"";

    public static void MapCommunity(this WebApplication app)
    {
        app.MapGet("/api/v1/community", async (Database db, int? page, string? lang) =>
        {
            var p = Math.Clamp(page ?? 1, 1, 10000);
            var locale = LinuxAtlas.Modules.Catalog.Validation.Locale(lang);
            return Results.Ok(await db.Json($"SELECT jsonb_build_object('items',COALESCE((SELECT jsonb_agg(x) FROM (SELECT {Shape},(SELECT count(*) FROM linuxatlas.community_posts r WHERE r.parent_id=c.id AND r.status='published') AS \"replyCount\" FROM linuxatlas.community_posts c WHERE c.status='published' AND c.parent_id IS NULL AND c.locale=@locale ORDER BY c.created_at DESC,c.id LIMIT 20 OFFSET @offset)x),'[]'::jsonb),'total',(SELECT count(*) FROM linuxatlas.community_posts WHERE status='published' AND parent_id IS NULL AND locale=@locale),'page',@page)::text", ("locale", locale), ("page", p), ("offset", (p-1)*20)));
        });

        app.MapGet("/api/v1/community/{id:guid}", async (Database db, Guid id, int? page) =>
        {
            var post = await db.Json($"SELECT row_to_json(x)::text FROM (SELECT {Shape} FROM linuxatlas.community_posts WHERE id=@id AND parent_id IS NULL AND status='published')x", ("id",id));
            if (post.ValueKind == JsonValueKind.Null) return Results.NotFound();
            var p = Math.Clamp(page ?? 1, 1, 10000);
            var replies = await db.Json($"SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT {Shape} FROM linuxatlas.community_posts WHERE parent_id=@id AND status='published' ORDER BY created_at,id LIMIT 20 OFFSET @offset)x", ("id",id), ("offset",(p-1)*20));
            var total = await db.Json("SELECT to_json(count(*))::text FROM linuxatlas.community_posts WHERE parent_id=@id AND status='published'",("id",id));
            return Results.Ok(new {post,replies,page=p,total=total.GetInt32()});
        });

        app.MapPost("/api/v1/community", async (CommunityInput input, Database db) =>
        {
            if (!string.IsNullOrEmpty(input.Website) || string.IsNullOrWhiteSpace(input.AuthorName) || input.AuthorName.Length>80 || string.IsNullOrWhiteSpace(input.Body) || input.Body.Length>4000 || input.Title?.Length>160 || (input.ParentId is null && string.IsNullOrWhiteSpace(input.Title)) || input.Category is not ("question" or "experience" or "recommendation") || input.Locale is not ("zh-CN" or "en")) return Results.BadRequest();
            var id=Guid.CreateVersion7();
            // Only a public root topic accepts replies. The INSERT also closes the
            // check/write race if a topic is unpublished during submission.
            var n=await db.Execute("INSERT INTO linuxatlas.community_posts(id,parent_id,locale,category,author_name,title,body) SELECT @id,@parent,@locale,@category,@name,@title,@body WHERE @parent::uuid IS NULL OR EXISTS(SELECT 1 FROM linuxatlas.community_posts WHERE id=@parent AND parent_id IS NULL AND status='published')",("id",id),("parent",(object?)input.ParentId),("locale",input.Locale),("category",input.Category),("name",input.AuthorName.Trim()),("title",input.Title?.Trim()??""),("body",input.Body.Trim()));
            return n==0 ? Results.NotFound() : Results.Created("/community",new {id,status="pending"});
        }).RequireRateLimiting("community");

        var admin=app.MapGroup("/api/v1/admin/community").RequireAuthorization("admin");
        admin.MapGet("/posts", async (Database db, string? status, int? page) =>
        {
            var state=status is "published" or "rejected" ? status : "pending";
            var p=Math.Clamp(page??1,1,10000);
            return Results.Ok(await db.Json($"SELECT jsonb_build_object('items',COALESCE((SELECT jsonb_agg(x) FROM (SELECT {Shape} FROM linuxatlas.community_posts WHERE status=@status ORDER BY created_at DESC,id LIMIT 30 OFFSET @offset)x),'[]'::jsonb),'total',(SELECT count(*) FROM linuxatlas.community_posts WHERE status=@status),'page',@page)::text",("status",state),("page",p),("offset",(p-1)*30)));
        });
        admin.MapPut("/posts/{id:guid}", async (Guid id, CommunityReview review, Database db, HttpContext h) =>
        {
            if(review.Status is not ("published" or "rejected" or "pending"))return Results.BadRequest();
            if(!int.TryParse(h.Request.Headers.IfMatch.ToString().Trim('"'),out var revision))return Results.StatusCode(428);
            var n=await db.Mutate("UPDATE linuxatlas.community_posts c SET status=@status,revision=revision+1,reviewed_at=now() WHERE id=@id AND revision=@revision AND (@status<>'published' OR parent_id IS NULL OR EXISTS(SELECT 1 FROM linuxatlas.community_posts p WHERE p.id=c.parent_id AND p.status='published'))",Auth.Actor(h),"community.review",id,("id",id),("revision",revision),("status",review.Status));
            return n==0 ? Results.Conflict() : Results.NoContent();
        });
    }
}
