using BKRedNote.Service.Search.Models;
using BKRedNote.Shared.Events;
using Meilisearch;
using Wolverine;
using Wolverine.Attributes;

namespace BKRedNote.Service.Search.Features.Sync;

[WolverineHandler]
public class NoteCreatedHandler
{
    private readonly MeilisearchClient _client;
    private readonly ILogger<NoteCreatedHandler> _logger;

    public NoteCreatedHandler(MeilisearchClient client, ILogger<NoteCreatedHandler> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task Handle(NoteCreatedEvent message)
    {
        // [新增调试] 1. 确认收到消息，并打印关键数据验证反序列化
        _logger.LogInformation("⚡ [Search-Consumer] 收到 MQ 消息! NoteId: {NoteId}, Title: {Title}, Author: {Author}",
            message.NoteId, message.Title, message.AuthorName);

        try
        {
            var index = _client.Index("notes");

            var doc = new NoteIndex
            {
                Id = message.NoteId.ToString(),
                Title = message.Title,
                Content = message.Content,
                CoverImage = message.CoverImage,
                AuthorName = message.AuthorName,
                CreatedAtUnix = new DateTimeOffset(message.CreatedAt).ToUnixTimeSeconds(),
                LikeCount = 0
            };

            // [新增调试] 2. 确认开始调用外部服务 (Meilisearch)
            _logger.LogDebug("📝 [Search-Indexer] 正在向 Meilisearch 索引 'notes' 添加文档...");

            // 写入索引
            var task = await index.AddDocumentsAsync(new[] { doc });

            // [新增调试] 3. 打印 Meilisearch 返回的任务 ID (TaskUid)
            _logger.LogInformation("✅ [Search-Indexer] 写入指令已发送. Meili TaskUid: {TaskUid}, NoteId: {NoteId}",
                task.TaskUid, message.NoteId);
        }
        catch (Exception ex)
        {
            // [新增调试] 4. 捕获具体的索引错误
            _logger.LogError(ex, "❌ [Search-Indexer] 写入 Meilisearch 失败! NoteId: {NoteId}", message.NoteId);
            throw; // 抛出异常让 Wolverine 进行重试
        }
    }
}