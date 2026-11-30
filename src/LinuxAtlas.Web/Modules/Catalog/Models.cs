namespace LinuxAtlas.Modules.Catalog;

public sealed record LocalizedApplicationInput(string Locale,string Name,string Summary,string Description);
public sealed record CategoryTranslationInput(string Locale,string Name);
public sealed record CategoryInput(string Name, string Slug, CategoryTranslationInput[]? Translations=null);
public sealed record ChannelInput(string Name, string PackageType, string? Version, string SourceUrl, string? InstallCommand);
public sealed record ApplicationInput(string Name, string Slug, string Summary, string Description, string? WebsiteUrl, string? IconUrl, string? License, string Status, Guid[] CategoryIds, ChannelInput[] Channels, LocalizedApplicationInput[]? Translations=null, string[]? Screenshots=null);
public sealed record LoginInput(string Username, string Password);
public sealed record PasswordInput(string CurrentPassword, string NewPassword);

public static class Validation
{
    public static string Locale(string? value)=>value?.StartsWith("en",StringComparison.OrdinalIgnoreCase)==true?"en":"zh-CN";
    public static bool Slug(string? s) => s is {Length: >0 and <=100} && System.Text.RegularExpressions.Regex.IsMatch(s, "^[a-z0-9]+(?:-[a-z0-9]+)*$");
public static bool Url(string? s) => string.IsNullOrWhiteSpace(s) || (s.Length <= 2048 && Uri.TryCreate(s, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" && string.IsNullOrEmpty(uri.UserInfo));
public static bool AssetUrl(string? s) => Url(s) || (!string.IsNullOrWhiteSpace(s) && s.Length <= 2048 && s.StartsWith('/') && !s.StartsWith("//") && !s.Contains("..", StringComparison.Ordinal));
    public static string? Check(ApplicationInput a)
    {
        if(string.IsNullOrWhiteSpace(a.Name) || a.Name.Length > 160 || !Slug(a.Slug)) return "名称必填且最多160字；slug只允许小写字母、数字和连字符。";
        if(string.IsNullOrWhiteSpace(a.Summary) || a.Summary.Length > 400 || a.Description is null || a.Description.Length > 30000) return "简介必填且最多400字，详情最多30000字。";
if(a.Status is not ("draft" or "published") || !Url(a.WebsiteUrl) || !AssetUrl(a.IconUrl) || a.License?.Length >100) return "状态或网址、许可证格式不正确。";
        if(a.Screenshots?.Length>12 || a.Screenshots?.Any(x=>!AssetUrl(x)||string.IsNullOrWhiteSpace(x))==true)return "截图最多12张，必须使用HTTP(S)地址或本站 /media/ 路径。";
        if(a.CategoryIds is null || a.CategoryIds.Length >20 || a.Channels is null || a.Channels.Length >20) return "分类及安装来源最多各20项。";
        if(a.Translations?.Length>5 || a.Translations?.Any(t=>t.Locale is not "en" || string.IsNullOrWhiteSpace(t.Name)||t.Name.Length>160||string.IsNullOrWhiteSpace(t.Summary)||t.Summary.Length>400||t.Description.Length>30000)==true)return "英文名称、简介或详情格式不正确。";
        if(a.Channels.Any(c=>c is null || string.IsNullOrWhiteSpace(c.Name) || c.Name.Length >100 || string.IsNullOrWhiteSpace(c.PackageType) || c.PackageType.Length>40 || string.IsNullOrWhiteSpace(c.SourceUrl) || !Url(c.SourceUrl) || c.InstallCommand?.Length >2000 || c.Version?.Length>100)) return "安装来源的名称、包类型和HTTP(S)网址必填，请检查长度。";
        return null;
    }
}
