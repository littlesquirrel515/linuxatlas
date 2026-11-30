using LinuxAtlas.Infrastructure;
using LinuxAtlas.Modules.Identity;
using System.Text.Json;
namespace LinuxAtlas.Modules.Catalog;

public static class Endpoints
{
    static readonly string[] EnglishFeatured =
    [
        "firefox", "libreoffice", "vscode", "vlc", "steam", "thunderbird", "gimp", "obs-studio",
        "blender", "discord", "signal", "obsidian", "keepassxc", "bitwarden", "krita", "inkscape",
        "audacity", "kdenlive", "telegram", "chromium"
    ];

    static readonly string[] ChineseFeatured =
    [
        "wechat", "qq", "wps-office", "firefox", "vscode", "vlc", "steam", "libreoffice",
        "obsidian", "obs-studio", "gimp", "blender", "krita", "inkscape", "thunderbird"
    ];

    const string Shape="jsonb_build_object('id',a.id,'name',COALESCE(at.name,a.name),'slug',a.slug,'summary',COALESCE(at.summary,a.summary),'description',COALESCE(at.description,a.description),'websiteUrl',a.website_url,'iconUrl',a.icon_url,'license',a.license,'status',a.status,'revision',a.revision,'updatedAt',a.updated_at,'screenshots',COALESCE((SELECT m.screenshots FROM linuxatlas.application_metadata m WHERE m.application_id=a.id),'[]'::jsonb),'categories',COALESCE((SELECT jsonb_agg(jsonb_build_object('id',c.id,'name',COALESCE(ct.name,c.name),'slug',c.slug) ORDER BY COALESCE(ct.name,c.name)) FROM linuxatlas.categories c JOIN linuxatlas.application_categories ac ON ac.category_id=c.id LEFT JOIN linuxatlas.category_translations ct ON ct.category_id=c.id AND ct.locale=@lang WHERE ac.application_id=a.id),'[]'::jsonb),'channels',COALESCE((SELECT jsonb_agg(jsonb_build_object('name',ch.name,'packageType',ch.package_type,'version',ch.version,'sourceUrl',ch.source_url,'installCommand',ch.install_command) ORDER BY ch.sort_order) FROM linuxatlas.channels ch WHERE ch.application_id=a.id),'[]'::jsonb),'translations',CASE WHEN @admin THEN COALESCE((SELECT jsonb_agg(jsonb_build_object('locale',x.locale,'name',x.name,'summary',x.summary,'description',x.description)) FROM linuxatlas.application_translations x WHERE x.application_id=a.id),'[]'::jsonb) ELSE '[]'::jsonb END)";
    static async Task<IResult> List(Database db,string? q,string? category,int? page,bool admin,string? requestedLanguage)
    {
        var lang=Validation.Locale(requestedLanguage);var p=Math.Clamp(page??1,1,100000);var query=(q??"").Trim();if(query.Length>200)return Results.BadRequest();
        var pattern="%"+query.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";
        var filter="(@admin OR a.status='published') AND (@q='' OR COALESCE(at.name,a.name) ILIKE @pattern OR COALESCE(at.summary,a.summary) ILIKE @pattern) AND (@cat='' OR EXISTS(SELECT 1 FROM linuxatlas.application_categories ac JOIN linuxatlas.categories c ON c.id=ac.category_id WHERE ac.application_id=a.id AND c.slug=@cat))";
        var order=admin?"a.updated_at DESC,a.id":"""
            CASE WHEN @q<>'' AND lower(COALESCE(at.name,a.name))=lower(@q) THEN 0 ELSE 1 END,
            CASE WHEN @q='' THEN array_position(@featured,a.slug) END NULLS LAST,
            CASE WHEN @lang='en' AND @q='' THEN lower(COALESCE(at.name,a.name)) END,
            a.updated_at DESC,a.id
            """;
        return Results.Ok(await db.Json($"SELECT jsonb_build_object('items',COALESCE((SELECT jsonb_agg(item ORDER BY position) FROM (SELECT {Shape} item,row_number() OVER (ORDER BY {order}) position FROM linuxatlas.applications a LEFT JOIN linuxatlas.application_translations at ON at.application_id=a.id AND at.locale=@lang WHERE {filter} ORDER BY position LIMIT 24 OFFSET @offset) t),'[]'::jsonb),'total',(SELECT count(*) FROM linuxatlas.applications a LEFT JOIN linuxatlas.application_translations at ON at.application_id=a.id AND at.locale=@lang WHERE {filter}),'page',@page,'pageSize',24)::text",("admin",admin),("lang",lang),("q",query),("pattern",pattern),("featured",lang=="en"?EnglishFeatured:ChineseFeatured),("cat",category??""),("offset",(p-1)*24),("page",p)));
    }
    public static void MapCatalog(this WebApplication app)
    {
        app.MapGet("/api/v1/locales",async(Database db)=>Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(jsonb_build_object('code',code,'name',name,'nativeName',native_name) ORDER BY sort_order),'[]'::jsonb)::text FROM linuxatlas.locales WHERE enabled")));
        app.MapGet("/api/v1/categories",async(Database db,string? lang)=>{var locale=Validation.Locale(lang);return Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(jsonb_build_object('id',c.id,'name',COALESCE(t.name,c.name),'slug',c.slug,'applicationCount',(SELECT count(*) FROM linuxatlas.application_categories ac JOIN linuxatlas.applications a ON a.id=ac.application_id WHERE ac.category_id=c.id AND a.status='published'),'translations',COALESCE((SELECT jsonb_agg(jsonb_build_object('locale',x.locale,'name',x.name)) FROM linuxatlas.category_translations x WHERE x.category_id=c.id),'[]'::jsonb)) ORDER BY COALESCE(t.name,c.name)),'[]'::jsonb)::text FROM linuxatlas.categories c LEFT JOIN linuxatlas.category_translations t ON t.category_id=c.id AND t.locale=@lang",("lang",locale)));});
        app.MapGet("/api/v1/applications",(Database db,string? q,string? category,int? page,string? lang)=>List(db,q,category,page,false,lang));
        app.MapGet("/api/v1/applications/{slug}",async(Database db,string slug,string? lang)=>{var locale=Validation.Locale(lang);var result=await db.Json($"SELECT ({Shape})::text FROM linuxatlas.applications a LEFT JOIN linuxatlas.application_translations at ON at.application_id=a.id AND at.locale=@lang WHERE a.slug=@slug AND a.status='published'",("slug",slug),("lang",locale),("admin",false));return result.ValueKind==JsonValueKind.Null?Results.NotFound():Results.Ok(result);});
        var admin=app.MapGroup("/api/v1/admin").RequireAuthorization("admin");
        admin.MapGet("/applications",(Database db,string? q,string? category,int? page,string? lang)=>List(db,q,category,page,true,lang));
        admin.MapGet("/applications/{id:guid}",async(Database db,Guid id)=>{var result=await db.Json($"SELECT ({Shape})::text FROM linuxatlas.applications a LEFT JOIN linuxatlas.application_translations at ON at.application_id=a.id AND at.locale='zh-CN' WHERE a.id=@id",("id",id),("lang","zh-CN"),("admin",true));return result.ValueKind==JsonValueKind.Null?Results.NotFound():Results.Ok(result);});
        admin.MapPost("/applications",async(ApplicationInput a,Database db,HttpContext c)=>{var error=Validation.Check(a);if(error!=null)return Results.Problem(statusCode:400,title:error);var id=await db.Save(a,null,null,Auth.Actor(c));return Results.Created($"/api/v1/admin/applications/{id}",new{id});});
        admin.MapPut("/applications/{id:guid}",async(Guid id,ApplicationInput a,Database db,HttpContext c)=>{
            var error=Validation.Check(a);if(error!=null)return Results.Problem(statusCode:400,title:error);
            if(!int.TryParse(c.Request.Headers["If-Match"].ToString().Trim('"'),out var revision))return Results.Problem(statusCode:428,title:"缺少编辑版本，请刷新。");
            await db.Save(a,id,revision,Auth.Actor(c));return Results.NoContent();
        });
        admin.MapPost("/categories",async(CategoryInput a,Database db,HttpContext c)=>{
            if(string.IsNullOrWhiteSpace(a.Name)||a.Name.Length>100||!Validation.Slug(a.Slug))return Results.Problem(statusCode:400,title:"分类名称或 slug 不正确。");
            var id=Guid.CreateVersion7();var en=a.Translations?.FirstOrDefault(x=>x.Locale=="en")?.Name??"";await db.Mutate("INSERT INTO linuxatlas.categories VALUES(@id,@name,@slug);INSERT INTO linuxatlas.category_translations(category_id,locale,name) SELECT @id,'en',@en WHERE @en<>''",Auth.Actor(c),"category.create",id,("id",id),("name",a.Name.Trim()),("slug",a.Slug),("en",en));return Results.Created($"/api/v1/categories",new{id});
        });
        admin.MapPut("/categories/{id:guid}",async(Guid id,CategoryInput a,Database db,HttpContext c)=>{
            if(string.IsNullOrWhiteSpace(a.Name)||a.Name.Length>100||!Validation.Slug(a.Slug))return Results.Problem(statusCode:400,title:"分类名称或 slug 不正确。");
            var en=a.Translations?.FirstOrDefault(x=>x.Locale=="en")?.Name??"";var n=await db.Mutate("UPDATE linuxatlas.categories SET name=@name,slug=@slug WHERE id=@id;DELETE FROM linuxatlas.category_translations WHERE category_id=@id AND locale='en';INSERT INTO linuxatlas.category_translations(category_id,locale,name) SELECT @id,'en',@en WHERE @en<>''",Auth.Actor(c),"category.update",id,("id",id),("name",a.Name.Trim()),("slug",a.Slug),("en",en));return n==0?Results.NotFound():Results.NoContent();
        });
        admin.MapDelete("/categories/{id:guid}",async(Guid id,Database db,HttpContext c)=>{var n=await db.Mutate("DELETE FROM linuxatlas.categories WHERE id=@id",Auth.Actor(c),"category.delete",id,("id",id));return n==0?Results.NotFound():Results.NoContent();});
        admin.MapGet("/audit",async(Database db)=>Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(t),'[]'::jsonb)::text FROM (SELECT l.id,a.username,l.action,l.entity_id AS \"entityId\",l.occurred_at AS \"occurredAt\" FROM linuxatlas.audit_logs l LEFT JOIN linuxatlas.admins a ON a.id=l.actor_id ORDER BY l.occurred_at DESC LIMIT 100)t")));
    }
}
