using System.Text.Json;

namespace LinuxAtlas.Modules.Monitoring;

public sealed record SoftwareSourceInput(Guid ApplicationId,string SourceType,string Url,bool Enabled,int CadenceMinutes,JsonElement? ParserConfig=null);
public sealed record UpdateReportInput(string? ReportedVersion,string? EvidenceUrl,string? Note,string? ReporterEmail,string? Website);
public sealed record ReviewInput(string Status,string? ReviewNote);
public sealed record ProviderInput(string Name,string BaseUrl,string Model,string SecretName,bool Enabled,int MaxInputChars,int MaxOutputTokens,int DailyRequestBudget);
public sealed record FetchResult(bool NotModified,byte[] Content,string ContentType,string ETag,string LastModified,Uri FinalUri);
public sealed record DetectionResult(bool NotModified,string Fingerprint,string Version,DateTimeOffset? PublishedAt,string[] PackageTypes,string[] Architectures,string EvidenceUrl,string Excerpt,string ETag,string LastModified,double Confidence);
public sealed record AiReleaseHint(string Version,DateTimeOffset? PublishedAt,string[] PackageTypes,string[] Architectures,double Confidence);

public interface IReleaseSourceDetector
{
    string SourceType { get; }
    Task<DetectionResult> CheckAsync(MonitorSource source,CancellationToken cancellationToken);
}

public interface IAiProvider
{
    Task<AiReleaseHint?> ExtractReleaseAsync(MonitorSource source,string excerpt,string inputHash,CancellationToken cancellationToken);
}

public sealed record MonitorSource(Guid Id,Guid ApplicationId,string ApplicationSlug,string ApplicationName,string SourceType,string Url,bool Enabled,int CadenceMinutes,JsonElement ParserConfig,string ETag,string LastModified,string LastFingerprint);
