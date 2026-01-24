using BKRedNote.Migrator;
using BKRedNote.Service.Content.Data;
using BKRedNote.Service.Identity.Data;
using BKRedNote.Service.Social.Data;
using Google.Protobuf.WellKnownTypes;
using ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);

// 1. 添加 Aspire 默认服务
builder.AddServiceDefaults();

// 2. 注册所有微服务的 DbContext (连接字符串名称要与 AppHost 对应)
builder.AddNpgsqlDbContext<IdentityDbContext>("identity-db");
builder.AddNpgsqlDbContext<ContentDbContext>("content-db");
builder.AddNpgsqlDbContext<SocialDbContext>("social-db");

// 3. 注册我们的泛型迁移器
builder.Services.AddScoped(typeof(DbMigrator<>));



var app = builder.Build();
// 4. 执行所有迁移任务
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        // 依次迁移三个数据库
        await scope.ServiceProvider.GetRequiredService<DbMigrator<IdentityDbContext>>().MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DbMigrator<ContentDbContext>>().MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DbMigrator<SocialDbContext>>().MigrateAsync();

        logger.LogInformation("🎉 所有数据库迁移任务圆满完成！");
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "❌ 迁移过程中发生致命错误");
        Environment.Exit(1); // 失败退出，Aspire 会检测到状态
    }
}

// 迁移完直接退出，不运行长期任务
Environment.Exit(0);
