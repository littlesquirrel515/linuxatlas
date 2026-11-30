using System.Security.Claims;
using LinuxAtlas.Infrastructure;
using LinuxAtlas.Modules.Catalog;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using System.Text.Json;
namespace LinuxAtlas.Modules.Identity;

public static class Auth
{
    static readonly PasswordHasher<string> Hasher=new();
    static readonly string DummyHash=Hasher.HashPassword("dummy","timing-only-password");
    public static Guid Actor(HttpContext c)=>Guid.Parse(c.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public static async Task ValidateSession(CookieValidatePrincipalContext c)
    {
        var id=c.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);if(!Guid.TryParse(id,out var key)){c.RejectPrincipal();return;}
        var row=await c.HttpContext.RequestServices.GetRequiredService<Database>().Json("SELECT json_build_object('v',session_version)::text FROM linuxatlas.admins WHERE id=@id",("id",key));
        if(row.ValueKind==JsonValueKind.Null || row.GetProperty("v").GetInt32().ToString()!=c.Principal!.FindFirstValue("version"))c.RejectPrincipal();
    }
    public static async Task CreateAdmin(Database db,IConfiguration config)
    {
        var username=config["Bootstrap:Username"]??"admin";var password=config["Bootstrap:Password"]??throw new InvalidOperationException("Bootstrap__Password is required.");
        if(password.Length<14 || password.Length>256)throw new InvalidOperationException("管理员密码须为14至256位。");
        await db.Execute("INSERT INTO linuxatlas.admins(id,username,password_hash) VALUES(@id,@user,@hash) ON CONFLICT(username) DO NOTHING",("id",Guid.CreateVersion7()),("user",username), ("hash",Hasher.HashPassword(username,password)));
        Console.WriteLine("Administrator bootstrap completed (existing accounts preserved).");
    }
    public static void MapIdentity(this WebApplication app)
    {
        app.MapGet("/api/v1/auth/csrf",(HttpContext c,IAntiforgery f)=>{c.Response.Headers.CacheControl="no-store";return Results.Ok(new{token=f.GetAndStoreTokens(c).RequestToken});});
        app.MapGet("/api/v1/auth/me",(HttpContext c)=>Results.Ok(new{username=c.User.Identity!.Name,role=c.User.FindFirstValue(ClaimTypes.Role)??"admin",displayName=c.User.FindFirstValue("displayName")??c.User.Identity.Name})).RequireAuthorization();
        app.MapPost("/api/v1/auth/login",async(LoginInput a,Database db,HttpContext c)=>{
            if(string.IsNullOrWhiteSpace(a.Username)||a.Username.Length>100||string.IsNullOrEmpty(a.Password)||a.Password.Length>256)return Results.Unauthorized();
            var row=await db.Json("SELECT json_build_object('id',id,'hash',password_hash,'v',session_version,'role',role,'displayName',display_name)::text FROM linuxatlas.admins WHERE username=@user",("user",a.Username));
            var exists=row.ValueKind!=JsonValueKind.Null;
            var result=Hasher.VerifyHashedPassword(a.Username,exists?row.GetProperty("hash").GetString()!:DummyHash,a.Password);
            if(!exists || result==PasswordVerificationResult.Failed)return Results.Unauthorized();
            var claims=new[]{new Claim(ClaimTypes.NameIdentifier,row.GetProperty("id").GetString()!),new Claim(ClaimTypes.Name,a.Username),new Claim(ClaimTypes.Role,row.GetProperty("role").GetString()??"admin"),new Claim("displayName",row.GetProperty("displayName").GetString()??a.Username),new Claim("version",row.GetProperty("v").GetInt32().ToString())};
            await c.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(new ClaimsIdentity(claims,CookieAuthenticationDefaults.AuthenticationScheme)));
            return Results.NoContent();
        }).RequireRateLimiting("login");
        app.MapPost("/api/v1/auth/logout",async(HttpContext c)=>{await c.SignOutAsync();return Results.NoContent();}).RequireAuthorization();
        app.MapPost("/api/v1/auth/password",async(PasswordInput a,Database db,HttpContext c)=>{
            if(a.NewPassword is null || a.NewPassword.Length<14||a.NewPassword.Length>256||a.CurrentPassword is null)return Results.Problem(statusCode:400,title:"新密码需要14至256位。");
            var id=Actor(c);var row=await db.Json("SELECT json_build_object('hash',password_hash)::text FROM linuxatlas.admins WHERE id=@id",("id",id));
            if(Hasher.VerifyHashedPassword(c.User.Identity!.Name!,row.GetProperty("hash").GetString()!,a.CurrentPassword)==PasswordVerificationResult.Failed)return Results.Problem(statusCode:400,title:"当前密码错误。");
            await db.Mutate("UPDATE linuxatlas.admins SET password_hash=@hash,session_version=session_version+1 WHERE id=@id",id,"admin.password",id,("id",id),("hash",Hasher.HashPassword(c.User.Identity.Name!,a.NewPassword)));
            await c.SignOutAsync();return Results.NoContent();
        }).RequireAuthorization().RequireRateLimiting("login");
    }
}
