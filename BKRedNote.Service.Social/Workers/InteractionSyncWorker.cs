using BKRedNote.Service.Social.Data;
using BKRedNote.Service.Social.Entities;
using StackExchange.Redis;

namespace BKRedNote.Service.Social.Workers;

public class InteractionSyncWorker : BackgroundService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<InteractionSyncWorker> _logger;

    public InteractionSyncWorker(IConnectionMultiplexer redis, IServiceProvider serviceProvider, ILogger<InteractionSyncWorker> logger)
    {
        _redis = redis;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncLikesAsync();
                // 每 5 秒同步一次 (可配置)
                await Task.Delay(5000, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Sync failed");
            }
        }
    }

    private async Task SyncLikesAsync()
    {
        var db = _redis.GetDatabase();
        var dirtyKey = "social:dirty:likes";

        // 1. 获取所有变动过的 TargetId (Pop 出来，防止重复处理)
        // SPOP count 每次取 100 个，分批处理
        var targets = await db.SetPopAsync(dirtyKey, 100);
        if (targets.Length == 0) return;

        using var scope = _serviceProvider.CreateScope();
        var sqlContext = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        foreach (var targetRedisVal in targets)
        {
            long targetId = (long)targetRedisVal;
            var setKey = $"social:likes:{targetId}";

            // 2. 获取 Redis 中该笔记所有的点赞用户 ID
            // SMEMBERS 可能在大数据量下有性能问题，生产环境可用 SSCAN
            var userIdsInRedis = await db.SetMembersAsync(setKey);
            var activeUserIds = userIdsInRedis.Select(x => (long)x).ToHashSet();

            // 3. 对比数据库 (简单策略：全量覆盖或差异更新)
            // 这里演示差异更新：
            var dbInteractions = sqlContext.Interactions
                .Where(x => x.TargetId == targetId && x.Type == 0)
                .ToList();

            // A. 需要删除的 (DB有，Redis没有)
            var toRemove = dbInteractions.Where(x => !activeUserIds.Contains(x.UserId));
            sqlContext.Interactions.RemoveRange(toRemove);

            // B. 需要新增的 (Redis有，DB没有)
            var existingUserIds = dbInteractions.Select(x => x.UserId).ToHashSet();
            var toAdd = activeUserIds
                .Where(uid => !existingUserIds.Contains(uid))
                .Select(uid => new UserInteraction
                {
                    UserId = uid,
                    TargetId = targetId,
                    Type = 0
                });

            await sqlContext.Interactions.AddRangeAsync(toAdd);
        }

        await sqlContext.SaveChangesAsync();
        _logger.LogInformation($"Synced {targets.Length} changed notes to DB.");
    }
}