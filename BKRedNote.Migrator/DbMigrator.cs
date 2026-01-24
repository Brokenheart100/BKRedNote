// BKRedNote.Migrator/DbMigrator.cs
using Microsoft.EntityFrameworkCore;
using Polly;

public class DbMigrator<TContext>(
    TContext context,
    ILogger<DbMigrator<TContext>> logger) where TContext : DbContext
{
    public async Task MigrateAsync()
    {
        var dbName = typeof(TContext).Name;

        // 企业级标准：使用 Polly 指数退避重试（防止数据库容器还没准备好）
        var retryPolicy = Policy
            .Handle<Npgsql.NpgsqlException>(ex => ex.IsTransient)
            //.Handle<Exception>()
            .WaitAndRetryAsync(5,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                (ex, time) => logger.LogWarning("⚠️ 数据库 {Db} 连接失败，正在重试...", dbName));

        await retryPolicy.ExecuteAsync(async () =>
        {
            logger.LogInformation("⏳ 正在为 {Db} 应用迁移...", dbName);

            // 执行迁移
            await context.Database.MigrateAsync();

            logger.LogInformation("✅ {Db} 迁移成功！", dbName);
        });
    }
}