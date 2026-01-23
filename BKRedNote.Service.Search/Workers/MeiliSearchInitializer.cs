using Meilisearch;

namespace BKRedNote.Service.Search.Workers;

public class MeiliSearchInitializer : BackgroundService
{
    private readonly MeilisearchClient _client;
    private readonly ILogger<MeiliSearchInitializer> _logger;

    public MeiliSearchInitializer(MeilisearchClient client, ILogger<MeiliSearchInitializer> logger)
    {
        _client = client;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // 等待容器启动 (简单的重试策略)
            await Task.Delay(3000, stoppingToken);

            var index = _client.Index("notes");

            // 1. 创建索引 (如果不存在)
            await _client.CreateIndexAsync("notes", "id", stoppingToken);

            // 2. 配置可搜索字段 (权重从左到右递减)
            await index.UpdateSearchableAttributesAsync(new[]
            {
                "title",      // 标题权重最高
                "content",    // 其次是内容
                "authorName"  // 最后是作者
            }, stoppingToken);

            // 3. 配置可排序字段
            await index.UpdateSortableAttributesAsync(new[]
            {
                "createdAtUnix", // 按时间倒序
                "likeCount"      // 按热度排序
            }, stoppingToken);

            // 4. 配置中文分词 (Meilisearch 默认支持，无需额外插件，但可以配置停用词)
            // await index.UpdateStopWordsAsync(new[] { "的", "了", "是" }, stoppingToken);

            _logger.LogInformation("✅ Meilisearch 'notes' index configured successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to configure Meilisearch.");
        }
    }
}