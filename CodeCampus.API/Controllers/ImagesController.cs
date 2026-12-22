using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using webapi_new;

namespace CodeCampus.API.Controllers;

[ApiController, Authorize, Route("api/images")]
public sealed class ImagesController(AppDbContext db, IWebHostEnvironment host, IConfiguration configuration,CodeCampus.API.Services.ClusterBridge bridge) : ControllerBase
{
    // The browser crops to a fixed frame. Only decoded, freshly encoded pixels are stored.
    private const int MaxBytes = 2 * 1024 * 1024;

    private async Task<string?> ResolveAsync(int? sectionId, bool write, CancellationToken ct,int? courseId=null)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid)) return null;
        string key;
        if(courseId is int cid){
            var admin=User.IsInRole("Admin");
            var course=await db.Courses.Where(c=>c.Id==cid&&(admin||c.InstructorId==uid||
                (!write&&c.Sections.Any(s=>s.InstructorId==uid||s.Enrollments.Any(e=>e.StudentId==uid&&e.IsActive)))))
                .Select(c=>new{c.CreatedAt}).SingleOrDefaultAsync(ct);
            if(course==null)return null;
            key=$"course-{cid}-{course.CreatedAt.Ticks}";
        }
        else if (sectionId is int id)
        {
            var section = await db.Sections.AsNoTracking().Where(s => s.Id == id)
                .Select(s => new { s.InstructorId, s.CreatedAt,
                    Member = s.IsActive && s.Semester!.IsActive && s.Enrollments.Any(e => e.IsActive && e.StudentId == uid) })
                .SingleOrDefaultAsync(ct);
            if (section is null) return null;
            var owner = User.IsInRole("Admin") || User.IsInRole("Instructor") && section.InstructorId == uid;
            if (!owner && (write || !(User.IsInRole("Admin") || (User.IsInRole("Student") && section.Member)))) return null;
            key = $"section-{id}-{section.CreatedAt.Ticks}";
        }
        else
        {
            var created = await db.Users.Where(u => u.Id == uid).Select(u => u.CreatedAt).SingleAsync(ct);
            key = $"avatar-{uid}-{created.Ticks}";
        }
        var directory = configuration["Media:Directory"] ?? Path.Combine(host.ContentRootPath, "App_Data", "images");
        var root = Path.GetFullPath(directory, host.ContentRootPath);
        var relative = Path.GetRelativePath(host.WebRootPath, root);
        if (relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar) && !Path.IsPathRooted(relative))
            throw new InvalidOperationException("Image storage must be outside wwwroot.");
        return Path.Combine(root, key + ".jpg");
    }

    [HttpGet("courses/{courseId:int}"),HttpGet("avatar"), HttpGet("sections/{sectionId:int}")]
    public async Task<IActionResult> Read([FromRoute] int? sectionId, CancellationToken ct,[FromRoute]int? courseId=null)
    {
        var path = await ResolveAsync(sectionId, false, ct,courseId);
        Response.Headers.CacheControl="private, no-store";
        if(bridge.Enabled&&path!=null){
            var remote=await bridge.Get(Path.GetFileName(path),ct);
            if(remote!=null)return File(remote,"image/jpeg");
        }
        if(path!=null&&sectionId!=null&&!System.IO.File.Exists(path)){
            var parent=await db.Sections.Where(s=>s.Id==sectionId).Select(s=>s.CourseId).SingleAsync(ct);
            path=await ResolveAsync(null,false,ct,parent);
            if(bridge.Enabled&&path!=null){
                var remote=await bridge.Get(Path.GetFileName(path),ct);
                if(remote!=null)return File(remote,"image/jpeg");
            }
        }
        if (path == null) return Forbid();
        Response.Headers.CacheControl = "private, no-store";
        try { return File(await System.IO.File.ReadAllBytesAsync(path, ct), "image/jpeg"); }
        catch (FileNotFoundException) { return NoContent(); }
        catch (DirectoryNotFoundException) { return NoContent(); }
    }

    [HttpPut("courses/{courseId:int}"),HttpPut("avatar"), HttpPut("sections/{sectionId:int}"), RequestSizeLimit(MaxBytes)]
    public async Task<IActionResult> Upload([FromRoute] int? sectionId, CancellationToken ct,[FromRoute]int? courseId=null)
    {
        var path = await ResolveAsync(sectionId, true, ct,courseId);
        if (path == null) return Forbid();
        if (Request.ContentType != "image/jpeg") return StatusCode(415);
        using var bytes = new MemoryStream();
        await Request.Body.CopyToAsync(bytes, ct);
        if (bytes.Length == 0 || bytes.Length > MaxBytes) return BadRequest();
        using var data = SKData.CreateCopy(bytes.ToArray());
        using var codec = SKCodec.Create(data);
        var (width, height) = (sectionId.HasValue||courseId.HasValue) ? (1200, 640) : (360, 360);
        if (codec == null || codec.EncodedFormat != SKEncodedImageFormat.Jpeg ||
            codec.Info.Width != width || codec.Info.Height != height) return BadRequest();
        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap == null) return BadRequest();
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        if(bridge.Enabled){await bridge.Put(Path.GetFileName(path),encoded.ToArray(),ct);return NoContent();}
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            await System.IO.File.WriteAllBytesAsync(temp, encoded.ToArray(), ct);
            System.IO.File.Move(temp, path, true);
        }
        finally { System.IO.File.Delete(temp); }
        return NoContent();
    }

    [HttpDelete("courses/{courseId:int}"),HttpDelete("avatar"), HttpDelete("sections/{sectionId:int}")]
    public async Task<IActionResult> Remove([FromRoute] int? sectionId, CancellationToken ct,[FromRoute]int? courseId=null)
    {
        var path = await ResolveAsync(sectionId, true, ct,courseId);
        if (path == null) return Forbid();
        if(bridge.Enabled)await bridge.Remove(Path.GetFileName(path),ct);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        return NoContent();
    }
}
