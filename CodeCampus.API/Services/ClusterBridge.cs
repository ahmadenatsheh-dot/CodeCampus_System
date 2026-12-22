using System.Net;
using System.Text;
using System.Security.Cryptography;
using Microsoft.AspNetCore.RateLimiting;

namespace CodeCampus.API.Services;

// Optional private adapter. Never accept keys or signed URLs from the public client.
public sealed class ClusterBridge : IDisposable
{
    private readonly HttpClient bridge=new(){BaseAddress=new Uri("http://127.0.0.1:8012/"),Timeout=TimeSpan.FromSeconds(12)};
    private readonly HttpClient objects=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(20)};
    public bool Enabled {get;}
    public ClusterBridge(IConfiguration config)
    {
        Enabled=config.GetValue<bool>("Cluster:Enabled");
        if(!Enabled)return;
        var secret=config["Cluster:Token"];
        if(secret==null||secret.Length<32)throw new InvalidOperationException("Missing private gateway token.");
        bridge.DefaultRequestHeaders.Add("X-Bridge",secret);
    }
    public async Task<bool> Permit(string policy,string identity,int maximum,CancellationToken ct){
        var key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(policy+"|"+identity)));
        using var result=await bridge.PostAsync("rate/"+key,null,ct);
        result.EnsureSuccessStatusCode();
        return int.Parse(await result.Content.ReadAsStringAsync(ct))<=maximum;
    }
    public async Task<string?> Cached(long id){
        if(!Enabled)return null;
        try{using var ct=new CancellationTokenSource(250);return await bridge.GetStringAsync("cache/snapshot-"+id,ct.Token);}
        catch(Exception e) when(e is HttpRequestException or OperationCanceledException){return null;}
    }
    public async Task Cache(long id,string body){
        if(!Enabled||body.Length>512000)return;
        try{
            using var ct=new CancellationTokenSource(250);
            using var response=await bridge.PutAsync("cache/snapshot-"+id,new StringContent(body),ct.Token);
        }catch(Exception e) when(e is HttpRequestException or OperationCanceledException){/* SQL remains authoritative. */}
    }
    public async Task<byte[]?> Get(string name,CancellationToken ct){
        using var reply=await bridge.GetAsync("objects/"+name,ct);
        if(reply.StatusCode==HttpStatusCode.NotFound)return null;
        reply.EnsureSuccessStatusCode();
        var uri=new Uri(await reply.Content.ReadAsStringAsync(ct));
        if(uri.Scheme!="https")throw new InvalidOperationException("Use TLS for private storage.");
        return await objects.GetByteArrayAsync(uri,ct);
    }
    public async Task Put(string name,byte[] bytes,CancellationToken ct){
        using var response=await bridge.PutAsync("objects/"+name,new ByteArrayContent(bytes),ct);
        response.EnsureSuccessStatusCode();
    }
    public async Task Remove(string name,CancellationToken ct){
        using var response=await bridge.DeleteAsync("objects/"+name,ct);
        response.EnsureSuccessStatusCode();
    }
    public async Task<byte[]?> Pack(byte[]? pdf,CancellationToken ct){
        if(!Enabled||pdf==null)return pdf;
        var key=Guid.NewGuid().ToString("N")+".pdf";
        await Put(key,pdf,ct);
        return Encoding.ASCII.GetBytes("s3:"+key);
    }
    public async Task<byte[]?> Unpack(byte[]? data,CancellationToken ct){
        if(data==null||!data.AsSpan().StartsWith("s3:"u8))return data;
        if(!Enabled)throw new InvalidOperationException("Shared storage required.");
        return await Get(Encoding.ASCII.GetString(data,3,data.Length-3),ct);
    }
    public void Dispose(){bridge.Dispose();objects.Dispose();}
}

public sealed class SharedLimits(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context,ClusterBridge bridge){
        var policy=context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
        if(bridge.Enabled&&policy!=null){
            var id=context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value??context.Connection.RemoteIpAddress?.ToString()??"unknown";
            var limit=policy switch{"JoinSectionPolicy"=>10,"AuthMePolicy"=>30,"AuthResendVerificationPolicy" or "AuthForgotPasswordPolicy"=>3,_=>5};
            try{
                if(!await bridge.Permit(policy,id,limit,context.RequestAborted)){
                    context.Response.StatusCode=429;
                    context.Response.Headers.RetryAfter="60";
                    return;
                }
            }catch(Exception ex) when(ex is HttpRequestException or OperationCanceledException or FormatException){
                context.Response.StatusCode=503;return;
            }
        }
        await next(context);
    }
}
