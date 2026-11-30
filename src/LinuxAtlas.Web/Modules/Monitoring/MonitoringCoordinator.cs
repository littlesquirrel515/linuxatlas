using Npgsql;
using System.Text.Json;

namespace LinuxAtlas.Modules.Monitoring;

public sealed class MonitoringCoordinator(NpgsqlDataSource database,IEnumerable<IReleaseSourceDetector> detectors,IAiProvider ai,ILogger<MonitoringCoordinator> logger)
{
    public async Task<object> CheckAsync(Guid sourceId,CancellationToken token)
    {
        var source=await Load(sourceId,token)??throw new KeyNotFoundException("监控来源不存在。");if(!source.Enabled)throw new InvalidOperationException("监控来源已停用。");var detector=detectors.FirstOrDefault(x=>x.SourceType==source.SourceType)??throw new InvalidOperationException("不支持的监控来源类型。");
        try{
            var result=await detector.CheckAsync(source,token);if(result.NotModified){await UpdateSource(source,"unchanged",source.LastFingerprint,result.ETag,result.LastModified,"",token);return new{status="unchanged"};}
            if(result.Fingerprint==source.LastFingerprint){await UpdateSource(source,"unchanged",result.Fingerprint,result.ETag,result.LastModified,"",token);return new{status="unchanged"};}
            var version=result.Version;var packages=result.PackageTypes;var architectures=result.Architectures;var confidence=result.Confidence;var method=source.SourceType;
            if(string.IsNullOrWhiteSpace(version)&&!string.IsNullOrWhiteSpace(result.Excerpt)){var hint=await ai.ExtractReleaseAsync(source,result.Excerpt,result.Fingerprint,token);if(hint is not null){version=hint.Version;packages=hint.PackageTypes;architectures=hint.Architectures;confidence=hint.Confidence;method="ai-fallback";}}
            await using var connection=await database.OpenConnectionAsync(token);await using var transaction=await connection.BeginTransactionAsync(token);
            await using(var snapshot=new NpgsqlCommand("INSERT INTO linuxatlas.software_release_snapshots(id,source_id,version,published_at,package_types,architectures,fingerprint,evidence_url,excerpt_hash) VALUES(@id,@source,@version,@published,CAST(@packages AS jsonb),CAST(@architectures AS jsonb),@fingerprint,@evidence,@excerpt) ON CONFLICT(source_id,fingerprint) DO NOTHING",connection,transaction)){foreach(var(n,v)in new (string,object?)[]{("id",Guid.CreateVersion7()),("source",source.Id),("version",version),("published",result.PublishedAt),("packages",JsonSerializer.Serialize(packages)),("architectures",JsonSerializer.Serialize(architectures)),("fingerprint",result.Fingerprint),("evidence",result.EvidenceUrl),("excerpt",result.Fingerprint)})snapshot.Parameters.AddWithValue(n,v??DBNull.Value);await snapshot.ExecuteNonQueryAsync(token);}
            string current="";await using(var currentCommand=new NpgsqlCommand("SELECT COALESCE(max(NULLIF(version,'')),'') FROM linuxatlas.channels WHERE application_id=@app",connection,transaction)){currentCommand.Parameters.AddWithValue("app",source.ApplicationId);current=(string)(await currentCommand.ExecuteScalarAsync(token)??"");}
            var status="changed";if(!string.IsNullOrWhiteSpace(version)&&!string.Equals(version,current,StringComparison.OrdinalIgnoreCase)){await using var candidate=new NpgsqlCommand("INSERT INTO linuxatlas.update_candidates(id,application_id,source_id,current_version,candidate_version,diff,confidence,detection_method,evidence_url) VALUES(@id,@app,@source,@current,@candidate,CAST(@diff AS jsonb),@confidence,@method,@evidence) ON CONFLICT DO NOTHING",connection,transaction);foreach(var(n,v)in new (string,object)[]{("id",Guid.CreateVersion7()),("app",source.ApplicationId),("source",source.Id),("current",current),("candidate",version),("diff",JsonSerializer.Serialize(new{packageTypes=packages,architectures,publishedAt=result.PublishedAt})),("confidence",(decimal)confidence),("method",method),("evidence",result.EvidenceUrl)})candidate.Parameters.AddWithValue(n,v);if(await candidate.ExecuteNonQueryAsync(token)>0)status="candidate";}
            await using(var update=new NpgsqlCommand("UPDATE linuxatlas.software_sources SET etag=@etag,last_modified=@modified,last_fingerprint=@fingerprint,last_checked_at=now(),next_check_at=now()+make_interval(mins=>cadence_minutes),last_status=@status,last_error='',updated_at=now() WHERE id=@id",connection,transaction)){foreach(var(n,v)in new[]{("etag",result.ETag),("modified",result.LastModified),("fingerprint",result.Fingerprint),("status",status),("id",source.Id.ToString())})update.Parameters.AddWithValue(n,n=="id"?source.Id:v);await update.ExecuteNonQueryAsync(token);}
            await transaction.CommitAsync(token);return new{status,version,current};
        }catch(Exception error){logger.LogWarning(error,"Monitor source {SourceId} failed",sourceId);await UpdateSource(source,"failed",source.LastFingerprint,source.ETag,source.LastModified,error.Message[..Math.Min(500,error.Message.Length)],token);throw;}
    }

    public async Task<int> CheckDueAsync(int limit,CancellationToken token)
    {
        var ids=new List<Guid>();await using var command=database.CreateCommand("UPDATE linuxatlas.software_sources s SET next_check_at=now()+make_interval(mins=>s.cadence_minutes) WHERE s.id IN (SELECT id FROM linuxatlas.software_sources WHERE enabled AND next_check_at<=now() ORDER BY next_check_at FOR UPDATE SKIP LOCKED LIMIT @limit) RETURNING id");command.Parameters.AddWithValue("limit",limit);await using var reader=await command.ExecuteReaderAsync(token);while(await reader.ReadAsync(token))ids.Add(reader.GetGuid(0));await reader.DisposeAsync();foreach(var id in ids){try{await CheckAsync(id,token);}catch(Exception){} }return ids.Count;
    }

    async Task<MonitorSource?> Load(Guid id,CancellationToken token){await using var command=database.CreateCommand("SELECT s.id,s.application_id,a.slug,a.name,s.source_type,s.url,s.enabled,s.cadence_minutes,s.parser_config,s.etag,s.last_modified,s.last_fingerprint FROM linuxatlas.software_sources s JOIN linuxatlas.applications a ON a.id=s.application_id WHERE s.id=@id");command.Parameters.AddWithValue("id",id);await using var r=await command.ExecuteReaderAsync(token);return await r.ReadAsync(token)?new(r.GetGuid(0),r.GetGuid(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetBoolean(6),r.GetInt32(7),JsonDocument.Parse(r.GetString(8)).RootElement.Clone(),r.GetString(9),r.GetString(10),r.GetString(11)):null;}
    async Task UpdateSource(MonitorSource source,string status,string fingerprint,string etag,string modified,string error,CancellationToken token){await using var command=database.CreateCommand("UPDATE linuxatlas.software_sources SET etag=@etag,last_modified=@modified,last_fingerprint=@fingerprint,last_checked_at=now(),next_check_at=now()+make_interval(mins=>cadence_minutes),last_status=@status,last_error=@error,updated_at=now() WHERE id=@id");foreach(var(n,v)in new (string,object)[]{("etag",etag),("modified",modified),("fingerprint",fingerprint),("status",status),("error",error),("id",source.Id)})command.Parameters.AddWithValue(n,v);await command.ExecuteNonQueryAsync(token);}
}

public sealed class MonitoringWorker(IServiceProvider services,IConfiguration configuration,ILogger<MonitoringWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!configuration.GetValue("Monitoring:Enabled",false)){logger.LogInformation("Software monitoring worker is disabled. Manual checks remain available.");return;}
        while(!stoppingToken.IsCancellationRequested){try{using var scope=services.CreateScope();await scope.ServiceProvider.GetRequiredService<MonitoringCoordinator>().CheckDueAsync(10,stoppingToken);}catch(Exception error){logger.LogError(error,"Monitoring worker cycle failed");}await Task.Delay(TimeSpan.FromMinutes(5),stoppingToken);}
    }
}
