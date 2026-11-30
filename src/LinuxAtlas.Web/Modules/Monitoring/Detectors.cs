using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace LinuxAtlas.Modules.Monitoring;

static partial class DetectorHelpers
{
    public static string Hash(byte[] content)=>Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
    public static string Excerpt(byte[] content)=>Encoding.UTF8.GetString(content.AsSpan(0,Math.Min(content.Length,12000))).Replace('\0',' ');
    public static string Version(string value)=>VersionPattern().Match(value).Groups[1].Value;
    public static string[] Packages(IEnumerable<string> names)=>names.SelectMany(n=>new[]{"deb","rpm","flatpak","appimage","tar.gz","snap"}.Where(x=>n.Contains(x,StringComparison.OrdinalIgnoreCase))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    public static string[] Architectures(IEnumerable<string> names)=>names.SelectMany(n=>new[]{"x86_64","amd64","arm64","aarch64","loongarch64"}.Where(x=>n.Contains(x,StringComparison.OrdinalIgnoreCase))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    [GeneratedRegex(@"(?i)(?:^|[^0-9])v?([0-9]+(?:\.[0-9]+){1,4}(?:[-+._][a-z0-9.-]+)?)")]
    private static partial Regex VersionPattern();
}

public sealed class GitHubReleaseDetector(SafeHttpFetcher fetcher):IReleaseSourceDetector
{
    public string SourceType=>"github-releases";
    public async Task<DetectionResult> CheckAsync(MonitorSource source,CancellationToken token)
    {
        var url=source.Url;
        if(Uri.TryCreate(url,UriKind.Absolute,out var uri)&&uri.Host.Equals("github.com",StringComparison.OrdinalIgnoreCase)){
            var parts=uri.AbsolutePath.Trim('/').Split('/');if(parts.Length>=2)url=$"https://api.github.com/repos/{parts[0]}/{parts[1]}/releases/latest";
        }
        var fetched=await fetcher.GetAsync(url,source.ETag,source.LastModified,token);if(fetched.NotModified)return new(true,source.LastFingerprint,"",null,[],[],source.Url,"",fetched.ETag,fetched.LastModified,1);
        using var json=JsonDocument.Parse(fetched.Content);var root=json.RootElement;
        var version=root.TryGetProperty("tag_name",out var tag)?tag.GetString()??"":"";var evidence=root.TryGetProperty("html_url",out var html)?html.GetString()??source.Url:source.Url;
        var published=root.TryGetProperty("published_at",out var date)&&date.ValueKind==JsonValueKind.String&&DateTimeOffset.TryParse(date.GetString(),out var parsed)?parsed:(DateTimeOffset?)null;
        var names=root.TryGetProperty("assets",out var assets)?assets.EnumerateArray().Select(x=>x.TryGetProperty("name",out var n)?n.GetString()??"":"").ToArray():[];
        return new(false,DetectorHelpers.Hash(fetched.Content),version,published,DetectorHelpers.Packages(names),DetectorHelpers.Architectures(names),evidence,DetectorHelpers.Excerpt(fetched.Content),fetched.ETag,fetched.LastModified,string.IsNullOrWhiteSpace(version)?.4:1);
    }
}

public sealed class RssReleaseDetector(SafeHttpFetcher fetcher):IReleaseSourceDetector
{
    public string SourceType=>"rss";
    public async Task<DetectionResult> CheckAsync(MonitorSource source,CancellationToken token)
    {
        var fetched=await fetcher.GetAsync(source.Url,source.ETag,source.LastModified,token);if(fetched.NotModified)return new(true,source.LastFingerprint,"",null,[],[],source.Url,"",fetched.ETag,fetched.LastModified,1);
        var document=XDocument.Parse(Encoding.UTF8.GetString(fetched.Content));var entries=document.Descendants().Where(x=>x.Name.LocalName is "entry" or "item").ToArray();
        static string Title(XElement x)=>x.Elements().FirstOrDefault(e=>e.Name.LocalName=="title")?.Value??"";
        static bool PreRelease(string value)=>Regex.IsMatch(value,@"(?i)(?:pre[- ]?release|alpha|beta|release candidate|(?:^|[-_. ])rc\d*|test\d*|preview|nightly|canary|snapshot|\bdev\b)");
        var entry=entries.FirstOrDefault(x=>Regex.IsMatch(Title(x),@"(?i)\bstable\b")&&!PreRelease(Title(x)))??entries.FirstOrDefault(x=>!PreRelease(Title(x)))??entries.FirstOrDefault();var title=entry is null?"":Title(entry);
        var evidence=entry?.Elements().FirstOrDefault(x=>x.Name.LocalName=="link")?.Attribute("href")?.Value??entry?.Elements().FirstOrDefault(x=>x.Name.LocalName=="link")?.Value??source.Url;
        var rawDate=entry?.Elements().FirstOrDefault(x=>x.Name.LocalName is "published" or "updated" or "pubDate")?.Value;var published=DateTimeOffset.TryParse(rawDate,out var parsed)?parsed:(DateTimeOffset?)null;
        var version=DetectorHelpers.Version(title);return new(false,DetectorHelpers.Hash(fetched.Content),version,published,[],[],evidence,title,fetched.ETag,fetched.LastModified,string.IsNullOrWhiteSpace(version)?.45:.9);
    }
}

public sealed class MetadataReleaseDetector(SafeHttpFetcher fetcher):IReleaseSourceDetector
{
    public string SourceType=>"http-metadata";
    public async Task<DetectionResult> CheckAsync(MonitorSource source,CancellationToken token)
    {
        var fetched=await fetcher.GetAsync(source.Url,source.ETag,source.LastModified,token);if(fetched.NotModified)return new(true,source.LastFingerprint,"",null,[],[],source.Url,"",fetched.ETag,fetched.LastModified,1);
        var excerpt=DetectorHelpers.Excerpt(fetched.Content);var version=DetectorHelpers.Version(excerpt);return new(false,DetectorHelpers.Hash(fetched.Content),version,null,DetectorHelpers.Packages([excerpt]),DetectorHelpers.Architectures([excerpt]),fetched.FinalUri.ToString(),excerpt,fetched.ETag,fetched.LastModified,string.IsNullOrWhiteSpace(version)?.2:.55);
    }
}

public sealed class FlathubReleaseDetector(SafeHttpFetcher fetcher):IReleaseSourceDetector
{
    public string SourceType=>"flathub";
    public async Task<DetectionResult> CheckAsync(MonitorSource source,CancellationToken token)
    {
        var fetched=await fetcher.GetAsync(source.Url,source.ETag,source.LastModified,token);if(fetched.NotModified)return new(true,source.LastFingerprint,"",null,[],[],source.Url,"",fetched.ETag,fetched.LastModified,1);
        var excerpt=DetectorHelpers.Excerpt(fetched.Content);var version="";DateTimeOffset? published=null;
        try{using var json=JsonDocument.Parse(fetched.Content);var root=json.RootElement;if(root.TryGetProperty("version",out var value))version=value.GetString()??"";if(root.TryGetProperty("release_date",out var date)&&DateTimeOffset.TryParse(date.GetString(),out var parsed))published=parsed;}catch(JsonException){}
        return new(false,DetectorHelpers.Hash(fetched.Content),version,published,["flatpak"],[],source.Url,excerpt,fetched.ETag,fetched.LastModified,string.IsNullOrWhiteSpace(version)?.35:.9);
    }
}
