using BKRedNote.Service.Search.Workers;
using Meilisearch;
using ServiceDefaults;
using Wolverine;
using Wolverine.Http;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// 1. 注入 Meilisearch Client
builder.Services.AddSingleton<MeilisearchClient>(sp =>
{
    var connStr = builder.Configuration.GetConnectionString("meilisearch");

    // 默认值
    string url = "http://localhost:7700";
    string apiKey = builder.Configuration["MEILI_MASTER_KEY"] ?? "masterKey123";

    if (!string.IsNullOrEmpty(connStr))
    {
        // [关键修复] 解析 Aspire 生成的复杂连接字符串
        // 格式示例: "Endpoint=http://localhost:50998;MasterKey=xyz..."
        if (connStr.Contains("Endpoint=", StringComparison.OrdinalIgnoreCase))
        {
            var dict = connStr.Split(';')
                .Select(x => x.Split('=', 2))
                .Where(x => x.Length == 2)
                .ToDictionary(x => x[0].Trim(), x => x[1].Trim(), StringComparer.OrdinalIgnoreCase);

            // 提取真正的 URL
            if (dict.TryGetValue("Endpoint", out var ep)) url = ep;

            // [重要] Aspire 会自动生成强密码，必须用连接字符串里的这个，否则连不上！
            if (dict.TryGetValue("MasterKey", out var key)) apiKey = key;
        }
        else if (connStr.StartsWith("http"))
        {
            // 兼容旧的纯 URL 格式
            url = connStr;
        }
    }

    Console.WriteLine($"✅ [Meilisearch] Connecting to: {url}");

    return new MeilisearchClient(url, apiKey);
});

// 2. 注册初始化任务
builder.Services.AddHostedService<MeiliSearchInitializer>();

// 3. Wolverine 配置 (RabbitMQ)
builder.Host.UseWolverine(opts =>
{
    var rabbitStr = builder.Configuration.GetConnectionString("messaging");
    opts.UseRabbitMq(new Uri(rabbitStr!))
        .AutoProvision();
    //.EnableWolverineControlQueues();

    opts.ListenToRabbitQueue("note-created-queue")
        .UseDurableInbox();
    // 自动扫描 Handlers
    opts.Discovery.IncludeAssembly(typeof(Program).Assembly);
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddWolverineHttp();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapWolverineEndpoints();

app.UseAuthorization();

app.MapControllers();


//if (app.Environment.IsDevelopment())
//{
//    Task.Run(async () =>
//    {
//        await Task.Delay(3000); // 等3秒让服务启动
//        using var scope = app.Services.CreateScope();
//        var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();

//        Console.WriteLine("🚀 [Self-Test] 正在进行自我测试...");

//        await bus.PublishAsync(new BKRedNote.Shared.Events.NoteCreatedEvent(
//            999, "Self Test", "Content", "", 1, "Tester", DateTime.UtcNow
//        ));
//    });
//}

app.Run();
