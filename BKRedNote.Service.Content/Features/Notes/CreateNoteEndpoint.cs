using BKRedNote.Service.Content.Data;
using BKRedNote.Service.Content.Entities;
using IdGen; // 引入雪花算法
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using BKRedNote.Shared.Models;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Http;

namespace BKRedNote.Service.Content.Features.Notes;

[WolverineHandler]
public static class CreateNoteEndpoint
{
    // 标记为 HTTP POST，路径是 /api/note
    [Authorize]
    [WolverinePost("/api/note")]
    public static async Task<(Result<NoteCreatedResponse>, NoteCreatedEvent)> Handle(
        CreateNoteCommand cmd,           // 1. 从 Body 自动绑定
        ContentDbContext db,             // 2. 自动注入 DbContext
        IIdGenerator<long> idGen,        // 3. 自动注入服务
        ILogger<Note> logger,
        ClaimsPrincipal user
        //[FromHeader(Name = "X-User-Id")] string userIdStr
    )
    {
        // ▼▼▼ [修改 2] 直接从 Token (Claims) 中获取 ID ▼▼▼
        // NameIdentifier 通常对应 Token 里的 "sub" 或 "id"
        var userIdStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? user.FindFirst("sub")?.Value;

        logger.LogInformation("收到发布请求。标题: {Title}, UserID: {UserIdStr}", cmd.Title, userIdStr);

        // 2. 优雅的空值检查
        if (string.IsNullOrEmpty(userIdStr) || !long.TryParse(userIdStr, out var userId))
        {
            logger.LogWarning("鉴权失败: Token 有效但无法提取 UserID");
            throw new UnauthorizedAccessException("无法获取用户ID，Token 解析失败。");
        }

        var note = new Note
        {
            Id = idGen.CreateId(),
            AuthorId = userId,
            AuthorName = "Momo",
            Title = cmd.Title,
            Content = cmd.Content,
            CoverImage = cmd.CoverImage ?? "",
            ImageUrls = cmd.ImageUrls ?? [],
            CreatedAt = DateTime.UtcNow,
            Status = 1
        };

        db.Notes.Add(note);
        await db.SaveChangesAsync();
        logger.LogInformation("笔记创建成功，ID: {NoteId}", note.Id);
        // 注意：这里不需要调 SaveChangesAsync！
        // Wolverine 的 EF Core 中间件会自动在方法结束时保存更改，并提交事务。

        // 返回一个元组 (Tuple)：
        // 参数1: HTTP 响应体 (会变成 JSON 返回给前端)
        // 参数2: 要发送的消息 (Wolverine 会自动把它发到 RabbitMQ)
        return (
            Result<NoteCreatedResponse>.Success(new NoteCreatedResponse(note.Id)),
            new NoteCreatedEvent(note.Id, note.Title)
        );
    }
}