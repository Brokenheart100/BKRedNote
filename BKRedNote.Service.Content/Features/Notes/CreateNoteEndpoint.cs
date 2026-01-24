using Amazon.Runtime.Internal;
using BKRedNote.Service.Content.Data;
using BKRedNote.Service.Content.Entities;
using BKRedNote.Shared.Events;
using BKRedNote.Shared.Models;
using IdGen;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Http;

namespace BKRedNote.Service.Content.Features.Notes;

[WolverineHandler]
public static class CreateNoteEndpoint
{
    [Authorize]
    [WolverinePost("/api/note")]
    public static async Task<(Result<NoteCreatedResponse>, NoteCreatedEvent)> Handle(
        CreateNoteCommand cmd,
        ContentDbContext db,
        IIdGenerator<long> idGen,
        CreateNoteRequest request,
        ILogger<Note> logger,
        ClaimsPrincipal user
    )
    {
        // [新增调试] 1. 请求入口
        logger.LogDebug("📥 [Content-API] 收到 CreateNote 请求: {Title}", cmd.Title);

        var userIdStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? user.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdStr) || !long.TryParse(userIdStr, out var userId))
        {
            logger.LogWarning("⛔ [Content-Auth] 鉴权失败: Token 有效但无法提取 UserID (userIdStr: {UserIdStr})", userIdStr);
            throw new UnauthorizedAccessException("无法获取用户ID，Token 解析失败。");
        }

        // [新增调试] 2. 确认用户解析成功
        logger.LogDebug("👤 [Content-Auth] 用户验证通过. UserId: {UserId}", userId);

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
            Tags = request.Tags ?? [],
            Status = 1
        };

        db.Notes.Add(note);

        // [新增调试] 3. 数据库操作前
        logger.LogDebug("💾 [Content-DB] 正在保存笔记到 PostgreSQL...");

        await db.SaveChangesAsync();

        //// [原有日志优化] 4. 数据库操作成功
        logger.LogInformation("✅ [Content-DB] 笔记已持久化. NoteId: {NoteId}", note.Id);

        var evt = new NoteCreatedEvent(
            note.Id, note.Title, note.Content,
            note.CoverImage, note.Tags, // [关键]
            note.AuthorId, note.AuthorName, note.CreatedAt
        );

        // [新增调试] 5. 确认消息即将进入 Outbox
        logger.LogInformation("📤 [Content-Outbox] 准备发布事件 NoteCreatedEvent -> RabbitMQ. NoteId: {NoteId}", note.Id);

        return (
            Result<NoteCreatedResponse>.Success(new NoteCreatedResponse(note.Id)),
            evt
        );
    }
}