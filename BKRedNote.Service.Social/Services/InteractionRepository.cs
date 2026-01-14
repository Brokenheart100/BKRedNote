using StackExchange.Redis;

namespace BKRedNote.Service.Social.Services;

public class InteractionRepository
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;

    public InteractionRepository(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _db = redis.GetDatabase();
    }

    // 批量查询当前用户对一组目标的点赞状态
    public async Task<Dictionary<long, (bool IsLiked, long Count)>> GetBatchLikeStatusAsync(long userId, List<long> targetIds)
    {
        var db = _redis.GetDatabase();
        var batch = db.CreateBatch(); // 开启管道模式

        var tasks = new List<Task>();
        var results = new Dictionary<long, (Task<bool> IsLikedTask, Task<long> CountTask)>();

        foreach (var id in targetIds)
        {
            var setKey = $"social:likes:{id}";

            // 同时发两个命令：
            // 1. SISMEMBER: 我点赞了吗？
            // 2. SCARD: 总共有多少赞？
            var isLikedTask = batch.SetContainsAsync(setKey, userId);
            var countTask = batch.SetLengthAsync(setKey);

            results[id] = (isLikedTask, countTask);
        }

        batch.Execute(); // 一次性发送所有命令

        await Task.WhenAll(results.Select(x => x.Value.IsLikedTask)); // 等待完成

        // 组装结果
        var finalResult = new Dictionary<long, (bool, long)>();
        foreach (var kvp in results)
        {
            finalResult[kvp.Key] = (kvp.Value.IsLikedTask.Result, kvp.Value.CountTask.Result);
        }

        return finalResult;
    }

    /// <summary>
    /// 原子切换点赞状态 (Toggle Like)
    /// </summary>
    /// <returns>最新是否已点赞 (true/false)</returns>
    public async Task<bool> ToggleInteractionAsync(long userId, long targetId, int type)
    {
        // Key 设计:
        // Set: "social:likes:{targetId}" -> 存储所有点赞该内容的用户ID
        // DirtySet: "social:dirty:likes" -> 存储近期有变动的 targetId (用于后台同步)

        string keySuffix = type switch
        {
            0 => "likes",
            1 => "collects",
            2 => "follows",
            _ => "unknown"
        };

        var setKey = $"social:{keySuffix}:{targetId}";
        var dirtyKey = $"social:dirty:{keySuffix}"; // 脏数据集合

        // Lua 脚本：判断存在则删除(取消)，不存在则添加(点赞)
        // 并将 targetId 加入脏集合，通知 Worker 稍后同步
        var script = @"
            if redis.call('SISMEMBER', KEYS[1], ARGV[1]) == 1 then
                redis.call('SREM', KEYS[1], ARGV[1])
                redis.call('SADD', KEYS[2], ARGV[2]) 
                return 0 -- 取消成功
            else
                redis.call('SADD', KEYS[1], ARGV[1])
                redis.call('SADD', KEYS[2], ARGV[2])
                return 1 -- 点赞成功
            end
        ";

        var result = await _db.ScriptEvaluateAsync(script,
            keys: new RedisKey[] { setKey, dirtyKey },
            values: new RedisValue[] { userId, targetId }
        );

        return (int)result == 1;
    }

    /// <summary>
    /// 获取当前计数
    /// </summary>
    public async Task<long> GetCountAsync(long targetId, int type)
    {
        string keySuffix = type == 0 ? "likes" : "collects"; // 简化演示
        var setKey = $"social:{keySuffix}:{targetId}";
        return await _db.SetLengthAsync(setKey);
    }
}