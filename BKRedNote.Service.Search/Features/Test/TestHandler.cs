using BKRedNote.Shared.Events;
using Wolverine;
using Wolverine.Attributes;

namespace BKRedNote.Service.Search.Features.Test;

[WolverineHandler]
public class TestHandler
{
    private readonly ILogger<TestHandler> _logger;

    public TestHandler(ILogger<TestHandler> logger)
    {
        _logger = logger;
    }

    // Wolverine 会自动发现这个 Handle 方法
    public void Handle(TestPingMessage message)
    {
        _logger.LogInformation("🚀 [Wolverine Success] 收到测试消息！内容: {Content}, 时间: {Time}",
            message.Content, message.SentTime);
    }
}