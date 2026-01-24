using BKRedNote.Service.Content.Data;
using BKRedNote.Service.Content.Fakers;
using BKRedNote.Shared.Events;
using Microsoft.AspNetCore.Mvc; // [必须引用] 提供 FromServices 特性
using Wolverine;
using Wolverine.Http;

namespace BKRedNote.Service.Content.Features.Test;

public static class SeedDataEndpoint
{
    [WolverinePost("/api/test/seed")]
    public static async Task<string> Handle(
        // 1. 从 URL 查询参数获取数量
        [FromQuery] int count,
        [FromServices] ContentDbContext db,
        [FromServices] IMessageBus bus,
        [FromServices] IHostEnvironment env,
        [FromServices] NoteFaker faker // 注入我们写好的 Faker
    )
    {
        // 安全检查：仅限开发环境
        if (!env.IsDevelopment())
        {
            return "❌ Seeding is only allowed in Development environment.";
        }

        // 限制数量
        if (count <= 0) count = 10;
        if (count > 50) count = 50;

        // 生成假数据
        var notes = faker.Generate(count);

        // 写入数据库
        db.Notes.AddRange(notes);
        await db.SaveChangesAsync();

        // 发送事件 (触发 Search Service 建立索引)
        foreach (var note in notes)
        {
            var evt = new NoteCreatedEvent(
                note.Id,
                note.Title,
                note.Content,
                note.CoverImage,
                note.Tags,
                note.AuthorId,
                note.AuthorName,
                note.CreatedAt
            );
            await bus.PublishAsync(evt);
        }

        return $"✅ 成功生成 {count} 条数据，并已发送同步事件！";
    }
}