using System.Net;
using System.Net.Http.Headers;

namespace LinuxAtlas.Modules.Monitoring;

public sealed class SafeHttpFetcher(IHttpClientFactory clients,IConfiguration configuration)
{
    const int MaximumBytes=2_000_000;

    public static async Task<Uri> EnsurePublicUriAsync(string value,CancellationToken cancellationToken)
    {
        if(!Uri.TryCreate(value,UriKind.Absolute,out var uri)||uri.Scheme!=Uri.UriSchemeHttps||string.IsNullOrWhiteSpace(uri.Host)||!string.IsNullOrEmpty(uri.UserInfo))throw new InvalidOperationException("监控地址必须是公开 HTTPS URL。");
        var addresses=await Dns.GetHostAddressesAsync(uri.DnsSafeHost,cancellationToken);
        if(addresses.Length==0||addresses.Any(IsPrivate))throw new InvalidOperationException("监控地址不能解析到本机或私有网络。");
        return uri;
    }

    public async Task<FetchResult> GetAsync(string url,string etag,string lastModified,CancellationToken cancellationToken)
    {
        var current=await EnsurePublicUriAsync(url,cancellationToken);
        var client=clients.CreateClient("monitoring");
        HttpResponseMessage? response=null;
        for(var redirect=0;redirect<=3;redirect++)
        {
            using var request=new HttpRequestMessage(HttpMethod.Get,current);
            request.Headers.UserAgent.ParseAdd("LinuxAtlas-Monitor/0.8 (+https://linuxatlas.invalid)");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/atom+xml",.9));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/rss+xml",.9));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml",.8));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html",.8));
            if(current.Host.Equals("api.github.com",StringComparison.OrdinalIgnoreCase)&&!string.IsNullOrWhiteSpace(configuration["Monitoring:GitHubToken"]))
            {
                request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",configuration["Monitoring:GitHubToken"]);
                request.Headers.TryAddWithoutValidation("X-GitHub-Api-Version","2022-11-28");
            }
            if(redirect==0&&EntityTagHeaderValue.TryParse(etag,out var parsedTag))request.Headers.IfNoneMatch.Add(parsedTag);
            if(redirect==0&&DateTimeOffset.TryParse(lastModified,out var modified))request.Headers.IfModifiedSince=modified;
            response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,cancellationToken);
            if(response.StatusCode!=HttpStatusCode.NotModified&&(int)response.StatusCode is >=300 and <400)
            {
                var location=response.Headers.Location;response.Dispose();
                if(location is null||redirect==3)throw new InvalidOperationException("监控来源重定向无效或超过3次限制。");
                current=await EnsurePublicUriAsync((location.IsAbsoluteUri?location:new Uri(current,location)).ToString(),cancellationToken);
                continue;
            }
            break;
        }
        using(response)
        {
        if(response is null)throw new InvalidOperationException("监控请求没有返回响应。");
        if(response.StatusCode==HttpStatusCode.NotModified)return new(true,[],"",etag,lastModified,current);
        response.EnsureSuccessStatusCode();
        if(response.Content.Headers.ContentLength>MaximumBytes)throw new InvalidOperationException("监控响应超过2MB限制。");
        await using var stream=await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer=new MemoryStream();var block=new byte[32_768];int read,total=0;
        while((read=await stream.ReadAsync(block,cancellationToken))>0){total+=read;if(total>MaximumBytes)throw new InvalidOperationException("监控响应超过2MB限制。");await buffer.WriteAsync(block.AsMemory(0,read),cancellationToken);}
        return new(false,buffer.ToArray(),response.Content.Headers.ContentType?.MediaType??"",response.Headers.ETag?.ToString()??"",response.Content.Headers.LastModified?.ToString("R")??"",current);
        }
    }

    static bool IsPrivate(IPAddress address)
    {
        if(IPAddress.IsLoopback(address)||address.IsIPv6LinkLocal||address.IsIPv6SiteLocal||address.IsIPv6Multicast)return true;
        if(address.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork){var b=address.GetAddressBytes();return b[0] is 0 or 10 or 127||b[0]==169&&b[1]==254||b[0]==172&&b[1]>=16&&b[1]<=31||b[0]==192&&b[1]==168||b[0]>=224;}
        if(address.IsIPv4MappedToIPv6)return IsPrivate(address.MapToIPv4());
        var bytes=address.GetAddressBytes();return (bytes[0]&0xfe)==0xfc;
    }
}
