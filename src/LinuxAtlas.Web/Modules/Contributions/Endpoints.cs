using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LinuxAtlas.Infrastructure;
using LinuxAtlas.Modules.Catalog;
using LinuxAtlas.Modules.Editorial;
using LinuxAtlas.Modules.Identity;
using Microsoft.AspNetCore.Identity;
namespace LinuxAtlas.Modules.Contributions;

public sealed record ContributorApplicationInput(string Name,string Email,string DesiredRole,string? PortfolioUrl,string Motivation,string? Website);
public sealed record ReviewInput(string Status,string? Note);
public sealed record ActivateInput(string Token,string Username,string DisplayName,string Password);
public static class ContributionEndpoints
{
 static readonly PasswordHasher<string> Hasher=new();
 static bool Email(string? s)=>!string.IsNullOrWhiteSpace(s)&&s.Length<=254&&System.Net.Mail.MailAddress.TryCreate(s,out var m)&&m.Address==s;
 static string Hash(string token)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
 static bool Can(HttpContext h,params string[] roles)=>roles.Contains(h.User.FindFirstValue(ClaimTypes.Role));
 public static void MapContributions(this WebApplication app)
 {
  app.MapPost("/api/v1/contributors/apply",async(ContributorApplicationInput x,Database db)=>{if(!string.IsNullOrEmpty(x.Website))return Results.BadRequest();if(string.IsNullOrWhiteSpace(x.Name)||x.Name.Length>100||!Email(x.Email)||x.DesiredRole is not("editor" or "publisher" or "both")||!Validation.Url(x.PortfolioUrl)||string.IsNullOrWhiteSpace(x.Motivation)||x.Motivation.Length>3000)return Results.Problem(statusCode:400,title:"请完整填写申请信息，个人说明最多3000字。");var id=Guid.CreateVersion7();await db.Execute("INSERT INTO linuxatlas.contributor_applications(id,name,email,desired_role,portfolio_url,motivation) VALUES(@id,@name,@email,@role,@portfolio,@motivation)",( "id",id),("name",x.Name.Trim()),("email",x.Email.Trim()),("role",x.DesiredRole),("portfolio",x.PortfolioUrl??""),("motivation",x.Motivation.Trim()));return Results.Created("/contribute",new{id});}).RequireRateLimiting("feedback");
  app.MapPost("/api/v1/contributors/activate",async(ActivateInput x,Database db)=>{if(string.IsNullOrWhiteSpace(x.Username)||x.Username.Length>100||string.IsNullOrWhiteSpace(x.DisplayName)||x.DisplayName.Length>100||x.Password.Length is <14 or >256)return Results.BadRequest();var hash=Hash(x.Token);var invite=await db.Json("SELECT json_build_object('id',i.id,'applicationId',a.id,'email',a.email,'role',a.desired_role)::text FROM linuxatlas.contributor_invites i JOIN linuxatlas.contributor_applications a ON a.id=i.application_id WHERE i.token_hash=@hash AND i.used_at IS NULL AND i.expires_at>now()",("hash",hash));if(invite.ValueKind==System.Text.Json.JsonValueKind.Null)return Results.Problem(statusCode:400,title:"邀请无效或已过期。");var id=Guid.CreateVersion7();await db.Execute("WITH used AS (UPDATE linuxatlas.contributor_invites SET used_at=now() WHERE id=@invite AND used_at IS NULL RETURNING id) INSERT INTO linuxatlas.admins(id,username,password_hash,role,display_name,email) SELECT @id,@user,@password,@role,@name,@email FROM used",("invite",invite.GetProperty("id").GetGuid()),("id",id),("user",x.Username.Trim()),("password",Hasher.HashPassword(x.Username.Trim(),x.Password)),("role",invite.GetProperty("role").GetString()),("name",x.DisplayName.Trim()),("email",invite.GetProperty("email").GetString()));return Results.NoContent();});
  var contributor=app.MapGroup("/api/v1/contributor").RequireAuthorization();
  contributor.MapGet("/submissions",async(Database db,HttpContext h)=>Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT id,kind,entity_id AS \"entityId\",status,review_note AS \"reviewNote\",created_at AS \"createdAt\" FROM linuxatlas.submissions WHERE author_id=@id ORDER BY created_at DESC LIMIT 100)x",("id",Auth.Actor(h)))));
  contributor.MapPost("/content",async(ContentInput x,EditorialStore store,Database db,HttpContext h)=>{if(!Can(h,"editor","both"))return Results.Forbid();var draft=x with{Status="draft"};var error=EditorialStore.Validate(draft);if(error!=null)return Results.Problem(statusCode:400,title:error);var entity=await store.Save(draft,null,0,Auth.Actor(h));var id=Guid.CreateVersion7();await db.Execute("INSERT INTO linuxatlas.submissions(id,kind,entity_id,author_id) VALUES(@id,'content',@entity,@author)",("id",id),("entity",entity),("author",Auth.Actor(h)));return Results.Created("/contribute",new{id,entity});});
  contributor.MapPost("/applications",async(ApplicationInput x,Database db,HttpContext h)=>{if(!Can(h,"publisher","both"))return Results.Forbid();var draft=x with{Status="draft"};var error=Validation.Check(draft);if(error!=null)return Results.Problem(statusCode:400,title:error);var entity=await db.Save(draft,null,null,Auth.Actor(h));var id=Guid.CreateVersion7();await db.Execute("INSERT INTO linuxatlas.submissions(id,kind,entity_id,author_id) VALUES(@id,'application',@entity,@author)",("id",id),("entity",entity),("author",Auth.Actor(h)));return Results.Created("/contribute",new{id,entity});});
  var admin=app.MapGroup("/api/v1/admin/contributors").RequireAuthorization("admin");
  admin.MapGet("/applications",async(Database db)=>Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT id,name,email,desired_role AS \"desiredRole\",portfolio_url AS \"portfolioUrl\",motivation,status,review_note AS \"reviewNote\",created_at AS \"createdAt\" FROM linuxatlas.contributor_applications ORDER BY created_at DESC LIMIT 200)x")));
  admin.MapPut("/applications/{id:guid}",async(Guid id,ReviewInput x,Database db,HttpContext h,HttpRequest request)=>{if(x.Status is not("approved" or "rejected"))return Results.BadRequest();if(x.Status=="rejected"){var n=await db.Mutate("UPDATE linuxatlas.contributor_applications SET status='rejected',review_note=@note,reviewed_by=@actor,reviewed_at=now() WHERE id=@id AND status='pending'",Auth.Actor(h),"contributor.reject",id,("id",id),("note",x.Note??""),("actor",Auth.Actor(h)));return n==0?Results.Conflict():Results.NoContent();}var token=Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));var invite=Guid.CreateVersion7();var changed=await db.Mutate("WITH accepted AS (UPDATE linuxatlas.contributor_applications SET status='approved',review_note=@note,reviewed_by=@actor,reviewed_at=now() WHERE id=@id AND status='pending' RETURNING id) INSERT INTO linuxatlas.contributor_invites(id,application_id,token_hash,expires_at) SELECT @invite,id,@hash,now()+interval '7 days' FROM accepted",Auth.Actor(h),"contributor.approve",id,("id",id),("note",x.Note??""),("actor",Auth.Actor(h)),("invite",invite),("hash",Hash(token)));if(changed==0)return Results.Conflict();return Results.Ok(new{inviteUrl=$"{request.Scheme}://{request.Host}/contribute?invite={Uri.EscapeDataString(token)}",expiresInDays=7});});
  admin.MapGet("/submissions",async(Database db)=>Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT s.id,s.kind,s.entity_id AS \"entityId\",s.status,s.review_note AS \"reviewNote\",s.created_at AS \"createdAt\",a.username,a.display_name AS \"displayName\",COALESCE(c.title,p.name) title FROM linuxatlas.submissions s JOIN linuxatlas.admins a ON a.id=s.author_id LEFT JOIN linuxatlas.contents c ON s.kind='content' AND c.id=s.entity_id LEFT JOIN linuxatlas.applications p ON s.kind='application' AND p.id=s.entity_id ORDER BY s.created_at DESC LIMIT 200)x")));
  admin.MapPut("/submissions/{id:guid}",async(Guid id,ReviewInput input,Database db,HttpContext context)=>{
    if(input.Status is not("approved" or "rejected"))return Results.BadRequest();
    var submission=await db.Json("SELECT json_build_object('kind',kind)::text FROM linuxatlas.submissions WHERE id=@id AND status='pending'",("id",id));
    if(submission.ValueKind==System.Text.Json.JsonValueKind.Null)return Results.Conflict();

    var isContent=submission.GetProperty("kind").GetString()=="content";
    var target=isContent?"linuxatlas.contents":"linuxatlas.applications";
    var publication=isContent?",published_at=CASE WHEN @entityStatus='published' THEN COALESCE(entity.published_at,now()) ELSE entity.published_at END":"";
    var sql=$"""
        WITH reviewed AS (
            UPDATE linuxatlas.submissions s
            SET status=@status,review_note=@note,reviewed_by=@actor,reviewed_at=now()
            WHERE s.id=@id AND s.status='pending'
              AND EXISTS (SELECT 1 FROM {target} entity WHERE entity.id=s.entity_id)
            RETURNING entity_id
        )
        UPDATE {target} entity
        SET status=@entityStatus,updated_at=now(),revision=entity.revision+1{publication}
        FROM reviewed
        WHERE entity.id=reviewed.entity_id
        """;
    var n=await db.Mutate(sql,Auth.Actor(context),"submission."+input.Status,id,
      ("status",input.Status),("note",input.Note??""),("actor",Auth.Actor(context)),
      ("id",id),("entityStatus",input.Status=="approved"?"published":"draft"));
    return n==0?Results.Conflict():Results.NoContent();
  });
 }
}
