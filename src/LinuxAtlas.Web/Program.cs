using LinuxAtlas.Infrastructure;
using LinuxAtlas.Modules.Catalog;
using LinuxAtlas.Modules.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Npgsql;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using System.Text.Json;
using LinuxAtlas.Modules.Editorial;
using LinuxAtlas.Modules.Contributions;
using LinuxAtlas.Modules.Monitoring;
using LinuxAtlas.Modules.AiAssist;
using LinuxAtlas.Modules.Community;

var builder=WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();builder.Logging.AddSimpleConsole(o=>o.SingleLine=true);
builder.Services.AddSingleton(NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Atlas") ?? throw new InvalidOperationException("请配置 ConnectionStrings__Atlas 或开发环境 user-secrets。")));
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<EditorialStore>();
builder.Services.AddHttpClient("monitoring",client=>client.Timeout=TimeSpan.FromSeconds(20)).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AutomaticDecompression=System.Net.DecompressionMethods.All,AllowAutoRedirect=false});
builder.Services.AddHttpClient("ai",client=>client.Timeout=TimeSpan.FromSeconds(35)).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AutomaticDecompression=System.Net.DecompressionMethods.All,AllowAutoRedirect=false});
builder.Services.AddSingleton<SafeHttpFetcher>();
builder.Services.AddSingleton<IReleaseSourceDetector,GitHubReleaseDetector>();
builder.Services.AddSingleton<IReleaseSourceDetector,RssReleaseDetector>();
builder.Services.AddSingleton<IReleaseSourceDetector,FlathubReleaseDetector>();
builder.Services.AddSingleton<IReleaseSourceDetector,MetadataReleaseDetector>();
builder.Services.AddSingleton<IAiProvider,OpenAiCompatibleProvider>();
builder.Services.AddSingleton<MonitoringCoordinator>();
builder.Services.AddSingleton<DesktopGallerySync>();
builder.Services.AddSingleton<NewsCollector>();
builder.Services.AddHostedService<MonitoringWorker>();
builder.Services.AddHostedService<NewsCollectionWorker>();
builder.Services.Configure<ForwardedHeadersOptions>(o=>{o.ForwardedHeaders=ForwardedHeaders.XForwardedFor|ForwardedHeaders.XForwardedProto;if(IPAddress.TryParse(builder.Configuration["TrustedProxy"],out var proxy))o.KnownProxies.Add(proxy);});
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath,"keys"))).SetApplicationName("LinuxAtlas");
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{
    o.Cookie.Name="atlas.session";o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Strict;
    o.Cookie.SecurePolicy=builder.Environment.IsDevelopment()?CookieSecurePolicy.SameAsRequest:CookieSecurePolicy.Always;
    o.ExpireTimeSpan=TimeSpan.FromHours(8);o.SlidingExpiration=true;
    o.Events.OnRedirectToLogin=c=>{c.Response.StatusCode=401;return Task.CompletedTask;};
    o.Events.OnRedirectToAccessDenied=c=>{c.Response.StatusCode=403;return Task.CompletedTask;};
    o.Events.OnValidatePrincipal=Auth.ValidateSession;
});
builder.Services.AddAuthorization(o=>o.AddPolicy("admin",p=>p.RequireRole("admin")));
builder.Services.AddAntiforgery(o=>{o.HeaderName="X-CSRF-TOKEN";o.Cookie.SameSite=SameSiteMode.Strict;o.Cookie.SecurePolicy=builder.Environment.IsDevelopment()?CookieSecurePolicy.SameAsRequest:CookieSecurePolicy.Always;});
builder.Services.AddRateLimiter(o=>{o.RejectionStatusCode=429;o.AddPolicy("login",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=6,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));o.AddPolicy("feedback",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=3,Window=TimeSpan.FromMinutes(10),QueueLimit=0}));o.AddPolicy("updates",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=5,Window=TimeSpan.FromMinutes(30),QueueLimit=0}));});
builder.Services.Configure<Microsoft.AspNetCore.RateLimiting.RateLimiterOptions>(o => o.AddPolicy("community", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit=5, Window=TimeSpan.FromMinutes(30), QueueLimit=0 })));
var app=builder.Build();
if(args.Contains("--inspect-db")){Console.WriteLine(await app.Services.GetRequiredService<Database>().Json("SELECT json_build_object('database',current_database(),'version',current_setting('server_version'),'atlasSchemaExists',EXISTS(SELECT 1 FROM information_schema.schemata WHERE schema_name='linuxatlas'))::text"));return;}
if(args.Contains("--verify-operations")){Console.WriteLine(await app.Services.GetRequiredService<Database>().Json("SELECT jsonb_build_object('schemaVersion',(SELECT max(version) FROM linuxatlas.schema_versions),'applications',(SELECT count(*) FROM linuxatlas.applications WHERE status='published'),'desktopGalleries',(SELECT jsonb_object_agg(slug,jsonb_array_length(screenshots)) FROM linuxatlas.contents WHERE kind='desktop'),'newsSources',(SELECT count(*) FROM linuxatlas.news_sources WHERE enabled),'pendingNews',(SELECT count(*) FROM linuxatlas.news_candidates WHERE status='pending'),'joinPage',(SELECT count(*)=1 FROM linuxatlas.contents WHERE kind='page' AND slug='join' AND status='published'))::text"));return;}
if(args.Contains("--migrate")){await app.Services.GetRequiredService<Database>().Migrate(Path.Combine(app.Environment.ContentRootPath,"Infrastructure"));Console.WriteLine("Schema migration completed.");return;}
if(args.Contains("--seed-content")||args.Contains("--seed-applications")){await ContentSeeder.Run(app.Services.GetRequiredService<NpgsqlDataSource>(),Path.Combine(app.Environment.ContentRootPath,"Seed"),args.Contains("--seed-applications"));return;}
if(args.Contains("--seed-missing-media")){await MediaSeeder.Run(app.Services.GetRequiredService<NpgsqlDataSource>(),Path.Combine(app.Environment.ContentRootPath,"Seed"));return;}
if(args.Contains("--sync-desktop-galleries")){Console.WriteLine(JsonSerializer.Serialize(await app.Services.GetRequiredService<DesktopGallerySync>().SyncAsync(CancellationToken.None)));return;}
if(args.Contains("--collect-news")){Console.WriteLine(JsonSerializer.Serialize(await app.Services.GetRequiredService<NewsCollector>().CollectDueAsync(true,CancellationToken.None)));return;}
if(args.Contains("--create-admin")){await Auth.CreateAdmin(app.Services.GetRequiredService<Database>(),builder.Configuration);return;}
app.UseForwardedHeaders();
app.Use(async(ctx,next)=>{
    if(ctx.Request.Path.StartsWithSegments("/api/v1/admin") || ctx.Request.Path.StartsWithSegments("/api/v1/auth"))ctx.Response.Headers.CacheControl="no-store";
    ctx.Response.Headers["X-Content-Type-Options"]="nosniff";
    ctx.Response.Headers["Referrer-Policy"]="same-origin";
    ctx.Response.Headers["Content-Security-Policy"]="default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' https: http:; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    try{await next();}
    catch(AntiforgeryValidationException){await Results.Problem(statusCode:400,title:"安全令牌失效，请刷新页面。").ExecuteAsync(ctx);}
    catch(PostgresException e) when(e.SqlState is "23505" or "23503"){await Results.Problem(statusCode:409,title:e.SqlState=="23505"?"标识已存在，请更换 slug 或用户名。":"分类仍被使用或引用数据不存在。").ExecuteAsync(ctx);}
    catch(InvalidOperationException e){app.Logger.LogWarning("Operation conflict: {Type}",e.GetType().Name);await Results.Problem(statusCode:409,title:"记录已改变，请刷新并重试。").ExecuteAsync(ctx);}
    catch(Exception e){app.Logger.LogError("Request failed: {Type}; Trace: {Trace}",e.GetType().Name,ctx.TraceIdentifier);await Results.Problem(statusCode:500,title:"服务暂时不可用。",extensions:new Dictionary<string,object?>{{"traceId",ctx.TraceIdentifier}}).ExecuteAsync(ctx);}
});
if(!app.Environment.IsDevelopment()){app.UseHsts();app.UseHttpsRedirection();}
app.UseAuthentication();app.UseAuthorization();app.UseRateLimiter();
app.Use(async(ctx,next)=>{if(ctx.Request.Path.StartsWithSegments("/api") && !HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method))await ctx.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(ctx);await next();});
app.UseDefaultFiles();app.UseStaticFiles();
app.MapGet("/health/live",()=>Results.Ok(new{status="ok"}));
app.MapGet("/health/ready",async(Database db)=>{await db.Execute("SELECT 1");return Results.Ok(new{status="ok"});});
app.MapIdentity();app.MapCatalog();app.MapEditorial();app.MapContributions();app.MapMonitoring();app.MapDesktopGalleries();app.MapNewsCollector();app.MapCommunity();
app.MapGet("/api/v1/applications/{slug}/metadata",async(Database db,string slug)=>Results.Ok(await db.Json("SELECT jsonb_build_object('sourceUrl',m.source_url,'checkedAt',m.checked_at,'developer',m.developer,'screenshots',m.screenshots,'licenseDetail',m.license_detail,'supportLevel',m.support_level,'platformNotes',m.platform_notes)::text FROM linuxatlas.application_metadata m JOIN linuxatlas.applications a ON a.id=m.application_id WHERE a.slug=@slug AND a.status='published'",("slug",slug))));
app.MapGet("/api/v1/applications/{slug}/related",async(Database db,string slug,string? lang)=>{var locale=Validation.Locale(lang);return Results.Ok(await db.Json("SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT a.slug,COALESCE(t.name,a.name) name,COALESCE(t.summary,a.summary) summary,a.icon_url AS \"iconUrl\" FROM linuxatlas.applications source JOIN linuxatlas.application_categories sc ON sc.application_id=source.id JOIN linuxatlas.application_categories rc ON rc.category_id=sc.category_id JOIN linuxatlas.applications a ON a.id=rc.application_id LEFT JOIN linuxatlas.application_translations t ON t.application_id=a.id AND t.locale=@lang WHERE source.slug=@slug AND a.id<>source.id AND a.status='published' GROUP BY a.id,t.name,t.summary ORDER BY count(*) DESC,a.updated_at DESC LIMIT 6)x",("slug",slug),("lang",locale)));});
app.MapGet("/contribute",(HttpRequest request)=>Results.Redirect("/contribute.html"+request.QueryString));
app.MapGet("/join",(HttpRequest request)=>Results.Redirect("/pages/join"+request.QueryString));
app.MapGet("/admin",()=>Results.Redirect("/admin.html"));
app.MapFallbackToFile("index.html");
app.Run();
