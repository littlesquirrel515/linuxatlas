using LinuxAtlas.Infrastructure;
using LinuxAtlas.Modules.Monitoring;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace LinuxAtlas.Modules.Editorial;

public sealed partial class DesktopGallerySync(SafeHttpFetcher fetcher,Database db,ILogger<DesktopGallerySync> logger)
{
    static readonly Dictionary<string,string[]> Sources=new(StringComparer.OrdinalIgnoreCase)
    {
        ["gnome"]=["https://release.gnome.org/50/","https://release.gnome.org/49/","https://release.gnome.org/48/","https://release.gnome.org/47/"],
        ["kde-plasma"]=["https://kde.org/plasma-desktop/","https://kde.org/announcements/plasma/6/6.7.0/","https://kde.org/announcements/plasma/6/6.6.0/"],
        ["xfce"]=["https://xfce.org/about/screenshots","https://xfce.org/about/tour","https://xfce.org/about/tour418"],
        ["cinnamon"]=["https://www.linuxmint.com/screenshots.php","https://cinnamon-spices.linuxmint.com/themes","https://cinnamon-spices.linuxmint.com/applets","https://cinnamon-spices.linuxmint.com/desklets"],
        ["mate"]=["https://mate-desktop.org/gallery/1.26/english/","https://mate-desktop.org/gallery/1.24/english/","https://mate-desktop.org/gallery/1.22/english/"],
        ["lxqt"]=["https://lxqt-project.org/screenshots/","https://lxqt-project.org/screenshots/pcmanfm-qt/","https://lxqt-project.org/screenshots/other/"],
        ["budgie"]=["https://buddiesofbudgie.org/","https://buddiesofbudgie.org/blog/budgie-10-10-released","https://buddiesofbudgie.org/blog/budgie-10-7-released"],
        ["cosmic"]=["https://system76.com/cosmic","https://system76.com/cosmic/ux","https://system76.com/support/pop-basics/"]
    };

    public async Task<Dictionary<string,int>> SyncAsync(CancellationToken token)
    {
        var counts=new Dictionary<string,int>();
        foreach(var (slug,pages) in Sources)
        {
            var images=new List<string>();
            foreach(var page in pages)
            {
                try
                {
                    var fetched=await fetcher.GetAsync(page,"","",token);var html=Encoding.UTF8.GetString(fetched.Content);
                    foreach(Match tag in ImageTag().Matches(html))
                    foreach(Match attr in ImageAttribute().Matches(tag.Value))
                    foreach(var candidate in attr.Groups[2].Value.Split(','))
                    {
                        var raw=WebUtility.HtmlDecode(candidate.Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries)[0]);
                        if(!Uri.TryCreate(fetched.FinalUri,raw,out var uri))continue;
                        if(uri.AbsolutePath.Equals("/_next/image",StringComparison.OrdinalIgnoreCase)&&QueryHelpers.ParseQuery(uri.Query).TryGetValue("url",out var nested)&&Uri.TryCreate(fetched.FinalUri,nested.ToString(),out var original))uri=original;
                        var clean=new UriBuilder(uri){Query=uri.Query,Fragment=""}.Uri.ToString();var path=uri.AbsolutePath.ToLowerInvariant();
                        if(uri.Scheme!="https"||!Raster().IsMatch(path)||Reject().IsMatch(path)||images.Contains(clean,StringComparer.OrdinalIgnoreCase))continue;
                        images.Add(clean);if(images.Count>=32)break;
                    }
                    if(images.Count>=32)break;
                }
                catch(Exception error){logger.LogWarning("Desktop gallery source failed for {Slug}: {Message}",slug,error.Message);}
            }
            if(images.Count>=20)await db.Execute("UPDATE linuxatlas.contents SET screenshots=CAST(@images AS jsonb),updated_at=now(),revision=revision+1 WHERE kind='desktop' AND slug=@slug",("images",JsonSerializer.Serialize(images)),("slug",slug));
            counts[slug]=images.Count;
        }
        return counts;
    }

    [GeneratedRegex(@"<(?:img|source)\b[^>]*>",RegexOptions.IgnoreCase)]private static partial Regex ImageTag();
    [GeneratedRegex("""\b(?:src|data-src|srcset)\s*=\s*(['"])(.*?)\1""",RegexOptions.IgnoreCase)]private static partial Regex ImageAttribute();
    [GeneratedRegex(@"\.(?:png|jpe?g|webp)(?:$|/)",RegexOptions.IgnoreCase)]private static partial Regex Raster();
    [GeneratedRegex(@"(?:logo|favicon|avatar|language|matomo|icon[-_.]|[-_.]icon|badge|distro-logo|testimonial)",RegexOptions.IgnoreCase)]private static partial Regex Reject();
}

public static class DesktopGalleryEndpoints
{
    public static void MapDesktopGalleries(this WebApplication app)=>app.MapPost("/api/v1/admin/desktops/sync-galleries",async(DesktopGallerySync sync,CancellationToken token)=>Results.Ok(await sync.SyncAsync(token))).RequireAuthorization("admin");
}
