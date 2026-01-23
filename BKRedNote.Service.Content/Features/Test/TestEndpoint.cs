using BKRedNote.Shared.Events;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Http;

namespace BKRedNote.Service.Content.Features.Test;

public static class TestEndpoint
{
    // 定义一个 GET 接口，允许匿名访问，方便浏览器直接测
    [WolverineGet("/api/test/ping")]
    public static async Task<string> Handle(IMessageBus bus)
    {
        var msg = new TestPingMessage("Hello RabbitMQ from Content Service", DateTime.UtcNow);

        // 发送消息
        await bus.PublishAsync(msg);

        return $"消息已发送: {msg.Content}";
    }
}