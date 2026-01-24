using Microsoft.Extensions.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache");

// ==========================================
// 1. 基础设施层 (Infrastructure)
// ==========================================

// Redis: 启用持久化卷，并添加 RedisCommander 管理界面
var redis = builder.AddRedis("redis")
    .WithDataVolume()
    .WithRedisCommander();

// RabbitMQ: 启用持久化卷，并启用 Management 插件 (Web UI)
var rabbitmq = builder.AddRabbitMQ("messaging")
    .WithDataVolume()
    .WithManagementPlugin();

// PostgreSQL: 启用持久化卷，并添加 PgAdmin 管理工具
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

// 预定义数据库 (后续微服务使用)
var identityDb = postgres.AddDatabase("identity-db");
var contentDb = postgres.AddDatabase("content-db");
var socialDb = postgres.AddDatabase("social-db");

// ==========================================
// 2. 服务层 (Services) - (第二阶段填充)
// ==========================================

// 1. 定义统一的 JWT 配置
var jwtKey = "ThisIsASecretKeyForDevEnvironmentOnly123!"; // 建议至少32位
var jwtIssuer = "BKRedNote";
var jwtAudience = "BKRedNoteClient";


var migrator = builder.AddProject<Projects.BKRedNote_Migrator>("migrator-task")
    .WithReference(identityDb)
    .WithReference(contentDb)
    .WithReference(socialDb)
    .WithEnvironment("Jwt__Key", jwtKey); // 避开启动检查

// 3. 注册 Identity Service
var identitySvc = builder.AddProject<Projects.BKRedNote_Service_Identity>("identity-svc")
    .WithReference(identityDb)  // 注入 DB 连接字符串
    .WithReference(redis)
    .WithEnvironment("Jwt__Key", jwtKey)      // 注意：双下划线代表 JSON 中的冒号 ":"
    .WithEnvironment("Jwt__Issuer", jwtIssuer)
    .WithEnvironment("Jwt__Audience", jwtAudience)
    .WaitForCompletion(migrator); // 🌟 关键

var minio = builder.AddMinioContainer("minio")
    .WithDataVolume("minio_data");

// 2. 添加 Meilisearch 容器
var meilisearch = builder.AddMeilisearch("meilisearch")
    .WithVolume("meili_data", "/meili_data"); // 持久化索引数据


var searchSvc = builder.AddProject<Projects.BKRedNote_Service_Search>("search-svc")
    .WithReference(rabbitmq) // 需要监听消息
    .WithReference(meilisearch) // 需要连接搜索引擎
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);




// 注册 Content Service
var contentSvc = builder.AddProject<Projects.BKRedNote_Service_Content>("content-svc")
    .WithReference(contentDb)
    .WithReference(minio)      // [关键] 自动注入连接字符串
    .WithReference(rabbitmq)
    .WithEnvironment("Jwt__Key", jwtKey)      // 必须一致！
    .WithEnvironment("Jwt__Issuer", jwtIssuer)
    .WithEnvironment("Jwt__Audience", jwtAudience)
    .WithEnvironment("IdentityUrl", identitySvc.GetEndpoint("http"))
    .WaitFor(rabbitmq)
    .WaitForCompletion(migrator); // 🌟 关键

var socialSvc = builder.AddProject<Projects.BKRedNote_Service_Social>("social-svc")
    .WithReference(socialDb)
    .WithReference(redis) // 必须连同一个 Redis
    .WithEnvironment("Jwt__Key", jwtKey)
    .WithEnvironment("Jwt__Issuer", jwtIssuer)
    .WithEnvironment("Jwt__Audience", jwtAudience)
    .WaitForCompletion(migrator); // 🌟 关键

var bffSvc = builder.AddProject<Projects.BKRedNote_Web_BFF>("bff-svc")
    .WithReference(searchSvc)
    .WithReference(contentSvc) // BFF 需要调用 Content
    .WithReference(socialSvc); // BFF 需要调用 Social


var gateway = builder.AddProject<Projects.BKRedNote_Gateway>("gateway")
    .WithReference(identitySvc) // 注入服务发现信息
    .WithReference(contentSvc)
    .WithReference(socialSvc)
    .WithReference(bffSvc)
    .WithEnvironment("Jwt__Key", jwtKey)      // 网关验签也需要
    .WithEnvironment("Jwt__Issuer", jwtIssuer)
    .WithEnvironment("Jwt__Audience", jwtAudience)
    .WithEnvironment("IdentityUrl", identitySvc.GetEndpoint("http"));

builder.AddJavaScriptApp("frontend1", "../Src/BKRedNote.Web")
    .WithReference(gateway) // [关键]: 这步操作会将网关地址注入到前端的环境变量中
    .WithHttpEndpoint(env: "PORT", port: 3456, name: "nuxt")
    .WithExternalHttpEndpoints() // 允许外部浏览器访问
    .WithEnvironment("NUXT_PUBLIC_API_BASE", gateway.GetEndpoint("http"))
    .WithOtlpExporter()
    .PublishAsDockerFile();


builder.Build().Run();



