using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Identity;
using Npgsql;

// Tests only rows it creates, with a temporary unique admin. No existing user,
// password or catalogue record is changed. All test rows are removed in finally.
var config=new ConfigurationBuilder().AddUserSecrets("linuxatlas-local-20260907").AddEnvironmentVariables().Build();
await using var source=NpgsqlDataSource.Create(config.GetConnectionString("Atlas")??throw new Exception("Atlas connection required"));
var actor=Guid.CreateVersion7();var user="community-test-"+actor.ToString("N");var password=Guid.NewGuid().ToString("N")+"-Test!";
var ids=new List<Guid>();var checks=0;
async Task Sql(string sql,params (string,object)[] args){await using var c=source.CreateCommand(sql);foreach(var(k,v) in args)c.Parameters.AddWithValue(k,v);await c.ExecuteNonQueryAsync();}
void Check(bool condition,string label){if(!condition)throw new Exception(label);checks++;Console.WriteLine("PASS "+label);}
var baseUrl=Environment.GetEnvironmentVariable("TEST_BASE_URL")??"http://127.0.0.1:5083";
using var http=new HttpClient(new HttpClientHandler{CookieContainer=new CookieContainer()}){BaseAddress=new Uri(baseUrl)};
using var admin=new HttpClient(new HttpClientHandler{CookieContainer=new CookieContainer()}){BaseAddress=new Uri(baseUrl)};
async Task Token(HttpClient client){var data=await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf");client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");client.DefaultRequestHeaders.Add("X-CSRF-TOKEN",data.GetProperty("token").GetString());}
async Task<Guid> Submit(string title,Guid? parent=null){var response=await http.PostAsJsonAsync("/api/v1/community",new{authorName="Integration test",title,body="Test only: <script>not executed</script>",category="experience",locale="en",parentId=parent,website=""});Check(response.StatusCode==HttpStatusCode.Created,"submission accepted pending");var json=await response.Content.ReadFromJsonAsync<JsonElement>();Check(json.GetProperty("status").GetString()=="pending","response says pending");var id=json.GetProperty("id").GetGuid();ids.Add(id);return id;}
async Task<HttpResponseMessage> Review(Guid id,string status,int revision){var request=new HttpRequestMessage(HttpMethod.Put,"/api/v1/admin/community/posts/"+id){Content=JsonContent.Create(new{status})};request.Headers.TryAddWithoutValidation("If-Match",revision.ToString());return await admin.SendAsync(request);}
try{
 await Sql("INSERT INTO linuxatlas.admins(id,username,password_hash) VALUES(@id,@user,@hash)",("id",actor),("user",user),("hash",new PasswordHasher<string>().HashPassword(user,password)));
 Check((await http.GetAsync("/api/v1/admin/community/posts")).StatusCode==HttpStatusCode.Unauthorized,"anonymous moderation denied");
 Check((await http.PostAsJsonAsync("/api/v1/community",new{})).StatusCode==HttpStatusCode.BadRequest,"CSRF required");
 await Token(http);await Token(admin);
 var login=await admin.PostAsJsonAsync("/api/v1/auth/login",new{username=user,password});Check(login.StatusCode==HttpStatusCode.NoContent,"temporary admin login");await Token(admin);
 var topic=await Submit("Community integration test "+actor);
 if(Environment.GetEnvironmentVariable("COMMUNITY_BROWSER_CHECK")=="yes"){
  var start=new System.Diagnostics.ProcessStartInfo("node"){WorkingDirectory=Path.GetFullPath("tests"),UseShellExecute=false};start.ArgumentList.Add("community-admin.mjs");
  start.Environment["COMMUNITY_TEST_USER"]=user;start.Environment["COMMUNITY_TEST_PASSWORD"]=password;start.Environment["COMMUNITY_TEST_TITLE"]="Community integration test "+actor;start.Environment["TEST_BASE_URL"]=baseUrl;
  using var process=System.Diagnostics.Process.Start(start)??throw new Exception("Browser test failed to launch");await process.WaitForExitAsync();Check(process.ExitCode==0,"admin review browser flow");
 }
 Check((await http.GetAsync("/api/v1/community/"+topic)).StatusCode==HttpStatusCode.NotFound,"pending topic is private");
 Check((await Review(topic,"published",1)).StatusCode==HttpStatusCode.NoContent,"admin publishes topic");
 Check((await Review(topic,"published",1)).StatusCode==HttpStatusCode.Conflict,"stale review rejected");
 var data=await http.GetFromJsonAsync<JsonElement>("/api/v1/community/"+topic);Check(data.GetProperty("post").GetProperty("title").GetString()!.Contains(actor.ToString()),"published topic readable");
 var reply=await Submit("",topic);
 data=await http.GetFromJsonAsync<JsonElement>("/api/v1/community/"+topic);Check(data.GetProperty("total").GetInt32()==0,"pending reply hidden");
 Check((await Review(reply,"published",1)).StatusCode==HttpStatusCode.NoContent,"admin publishes reply");
 data=await http.GetFromJsonAsync<JsonElement>("/api/v1/community/"+topic);Check(data.GetProperty("total").GetInt32()==1,"published reply visible");
 Check((await Review(topic,"rejected",2)).StatusCode==HttpStatusCode.NoContent,"admin unpublishes topic");
 Check((await http.GetAsync("/api/v1/community/"+topic)).StatusCode==HttpStatusCode.NotFound,"unpublished topic and replies hidden");
 var denied=await http.PostAsJsonAsync("/api/v1/community",new{authorName="test",title="",body="test",category="question",locale="en",parentId=topic});Check(denied.StatusCode==HttpStatusCode.NotFound,"replies to hidden topic rejected");
 Console.WriteLine($"COMMUNITY API PASS: {checks} checks.");
}finally{
 foreach(var id in ids.AsEnumerable().Reverse())await Sql("DELETE FROM linuxatlas.community_posts WHERE id=@id",("id",id));
 await Sql("DELETE FROM linuxatlas.audit_logs WHERE actor_id=@id;DELETE FROM linuxatlas.admins WHERE id=@id",("id",actor));
 Console.WriteLine("Temporary test rows cleaned up.");
}
