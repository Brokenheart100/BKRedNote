using BKRedNote.Service.Content.Data;
using BKRedNote.Service.Content.Entities;
using BKRedNote.Service.Content.Services;
using BKRedNote.Shared.Models;
using IdGen;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BKRedNote.Service.Content.Controllers;

[ApiController]
[Route("api/note")]
//[Authorize] // 需要登录
public class NoteController : ControllerBase
{
    private readonly ContentDbContext _db;
    private readonly OssService _oss;
    private readonly IIdGenerator<long> _idGen;

    public NoteController(ContentDbContext db, OssService oss, IIdGenerator<long> idGen)
    {
        _db = db;
        _oss = oss;
        _idGen = idGen;
    }

    // 1. 获取上传凭证 (前端上传前先调这个)
    [HttpGet("presigned-url")]
    public Result<object> GetUploadUrl(string fileName)
    {
        var url = _oss.GetPresignedUrl(fileName);
        // 返回 URL 和最终的文件 Key (路径)
        // 前端上传用 Url，提交表单用 Key
        return Result<object>.Success(new { uploadUrl = url });
    }

    // 2. 发布笔记
    [HttpPost]
    public async Task<Result<long>> CreateNote(CreateNoteDto dto)
    {
        // 从 Header 获取当前用户ID (网关注入的)
        var userId = long.Parse(Request.Headers["X-User-Id"]!);

        // 提取 Key：前端传来的可能是完整 URL，我们只需要 Key
        // 这里简化处理，假设前端传的就是 Key 或者 URL

        var note = new Note
        {
            Id = _idGen.CreateId(),
            AuthorId = userId,
            AuthorName = "Momo", // 实际应从 IdentityService 获取或缓存获取
            Title = dto.Title,
            Content = dto.Content,
            CoverImage = dto.Images.FirstOrDefault() ?? "",
            ImageUrls = dto.Images,
            CreatedAt = DateTime.UtcNow
        };

        _db.Notes.Add(note);
        await _db.SaveChangesAsync();

        return Result<long>.Success(note.Id);
    }
    
    // 3. 首页列表 (瀑布流)
    [HttpGet("feed")]
    [AllowAnonymous] // 允许游客访问
    public async Task<Result<List<Note>>> GetFeed(int page = 1)
    {
        var list = await _db.Notes
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * 10)
            .Take(10)
            .ToListAsync();

        return Result<List<Note>>.Success(list);
    }

    // 4. 获取笔记详情
    [HttpGet("{id}")]
    [AllowAnonymous] // 允许游客查看
    public async Task<Result<Note>> GetNote(long id)
    {
        var note = await _db.Notes.FirstOrDefaultAsync(x => x.Id == id);

        if (note == null)
            return Result<Note>.Failure("笔记不存在", 404);

        return Result<Note>.Success(note);
    }
}

public record CreateNoteDto(string Title, string Content, List<string> Images);