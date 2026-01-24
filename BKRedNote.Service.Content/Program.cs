// 系统核心库：字符串编码处理
// AWS S3 SDK：用于操作S3兼容对象存储（此处实际对接MinIO）
using Amazon.S3;
// 项目内部引用：内容服务的数据库上下文（EF Core）
using BKRedNote.Service.Content.Data;
// 项目内部引用：对象存储（OSS）业务服务
using BKRedNote.Service.Content.Services;
using BKRedNote.Shared.Events;
// 项目共享库：通用扩展方法（如雪花ID、配置扩展等）
using BKRedNote.Shared.Extensions;
// ASP.NET Core JWT认证核心包
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

// JWT令牌验证核心类
using Microsoft.IdentityModel.Tokens;
using ServiceDefaults;
using System.Text;
using BKRedNote.Service.Content.Fakers;
// Wolverine：.NET现代化消息队列+HTTP处理框架（替代MediatR+部分MVC功能）
using Wolverine;
// Wolverine与EF Core事务集成：确保消息发送和数据库操作在同一事务中
using Wolverine.EntityFrameworkCore;
// Wolverine HTTP：基于Wolverine的轻量级HTTP端点
using Wolverine.Http;
// Wolverine RabbitMQ：Wolverine的RabbitMQ消息传输适配
using Wolverine.RabbitMQ;

// ===================== 1. 初始化ASP.NET Core应用构建器 =====================
// 创建Web应用程序构建器，负责配置服务、中间件、配置项等核心初始化
var builder = WebApplication.CreateBuilder(args);

// 🔴 关键：添加.NET Aspire默认服务配置（服务发现、健康检查、配置管理等）
// 适用于微服务架构下的标准化配置，是Aspire框架的核心扩展
builder.AddServiceDefaults();

// 🔴 关键：注册PostgreSQL数据库上下文（ContentDbContext）
// 使用AddNpgsqlDbContext扩展方法，从配置中读取名为"content-db"的连接字符串
// 自动完成DbContext的依赖注入注册（作用域生命周期）
builder.AddNpgsqlDbContext<ContentDbContext>("content-db");

// 🔴 关键：注册Amazon S3客户端（单例），实际对接MinIO（S3兼容对象存储）
// 单例生命周期：避免频繁创建S3客户端连接，提升性能
builder.Services.AddSingleton<IAmazonS3>(sp =>
{
    // 从配置文件读取MinIO连接字符串（格式：Endpoint=xxx;AccessKey=xxx;SecretKey=xxx）
    var connStr = builder.Configuration.GetConnectionString("minio");

    // 将连接字符串按分号拆分，再按等号拆分为键值对字典，方便读取配置项
    var dict = connStr.Split(';')
        .Select(x => x.Split('=', 2)) // 限制拆分次数为2，避免值中包含等号的情况
        .ToDictionary(x => x[0], x => x[1]);

    // 从字典中提取MinIO核心配置
    var endpoint = dict["Endpoint"]; // MinIO服务地址（如http://localhost:9000）
    var accessKey = dict["AccessKey"]; // MinIO访问密钥
    var secretKey = dict["SecretKey"]; // MinIO秘密密钥

    // 配置S3客户端（适配MinIO）
    var config = new AmazonS3Config
    {
        UseHttp = true, // MinIO开发环境通常使用HTTP（生产建议HTTPS）
        ServiceURL = endpoint, // MinIO服务地址
        ForcePathStyle = true // 强制路径样式访问（MinIO必需，区别于AWS S3的虚拟主机样式）
    };

    // 创建并返回S3客户端实例
    return new AmazonS3Client(accessKey, secretKey, config);
});

// 注册对象存储业务服务（单例），依赖上面的IAmazonS3
builder.Services.AddSingleton<OssService>();

// 🔴 关键：读取JWT配置项，若缺失则抛出异常（确保配置完整性）
// Jwt:Key：签名密钥（必须足够长，建议32位以上）
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key missing");
// Jwt:Issuer：令牌签发者（此处验证时设为false，但仍读取配置备用）
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer missing");

// 2. 注册JWT认证服务
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // 配置JWT令牌验证参数
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true, // 验证签名密钥（必开，防止令牌被篡改）
            // 设置签名密钥：将字符串密钥转换为UTF8字节数组，再封装为对称安全密钥
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!)),
            ValidateIssuer = false, // 暂不验证签发者（开发阶段简化配置）
            ValidIssuer = jwtIssuer, // 合法签发者（备用，若开启ValidateIssuer则生效）
            ValidateAudience = false, // 暂不验证受众（开发阶段简化配置）
            ClockSkew = TimeSpan.Zero // 取消默认5分钟的时钟偏移（严格验证令牌过期时间）
        };
    });

// 注册MVC控制器（启用Controller/Action路由）
builder.Services.AddControllers();
// 注册OpenAPI/Swagger文档（开发阶段用于接口调试）
builder.Services.AddOpenApi();
// 注册雪花ID生成器（generatorId=1：分布式环境下的节点ID，避免ID重复）
builder.Services.AddSnowflakeId(generatorId: 1);

// 注册Wolverine HTTP端点支持（替代传统MVC的部分路由功能）
builder.Services.AddWolverineHttp();
// 🔴 关键：配置Wolverine（消息队列+事务+HTTP）
builder.Host.UseWolverine(opts =>
{
    // 读取RabbitMQ连接字符串
    var rabbitConnectionString = builder.Configuration.GetConnectionString("messaging");
    // 配置Wolverine使用RabbitMQ作为消息传输
    opts.UseRabbitMq(new Uri(rabbitConnectionString!))
        .AutoProvision(); // 自动创建RabbitMQ的交换机/队列（开发阶段便捷配置）

    opts.PublishMessage<BKRedNote.Shared.Events.NoteCreatedEvent>()
        .ToRabbitQueue("note-created-queue");

    // 启用EF Core事务集成：消息发送与数据库操作在同一事务中，保证一致性
    opts.UseEntityFrameworkCoreTransactions();

    // 指定Wolverine扫描当前程序集，发现消息处理器/HTTP端点
    opts.Discovery.IncludeAssembly(typeof(Program).Assembly);
});

builder.Services.AddSnowflakeId(generatorId: 1);
builder.Services.AddTransient<NoteFaker>();

// ===================== 2. 构建应用并配置中间件管道 =====================
var app = builder.Build();

// 映射.NET Aspire默认端点（健康检查、服务发现等）
app.MapDefaultEndpoints();
// 映射Wolverine的HTTP端点（基于Wolverine定义的接口）
app.MapWolverineEndpoints();

// 开发环境专属配置
if (app.Environment.IsDevelopment())
{
    // 启用Swagger/OpenAPI文档访问（默认地址：/swagger）
    app.MapOpenApi();
}

// 注释：禁用HTTPS重定向（开发阶段简化配置，生产建议启用）
//app.UseHttpsRedirection();

// 启用认证中间件（解析JWT令牌，设置用户身份）
app.UseAuthentication();
// 启用授权中间件（验证用户是否有访问资源的权限）
app.UseAuthorization();

// 🔴 开发环境：初始化数据库和对象存储桶
if (app.Environment.IsDevelopment())
{
    // 创建服务作用域（确保DbContext和OssService的生命周期正确）
    using var scope = app.Services.CreateScope();
    // 获取ContentDbContext实例
    var db = scope.ServiceProvider.GetRequiredService<ContentDbContext>();
    // 确保数据库存在（不存在则创建，仅创建库和表结构，不迁移数据）
    await db.Database.EnsureCreatedAsync();
    //await db.Database.MigrateAsync();

    // 获取OssService实例
    var oss = scope.ServiceProvider.GetRequiredService<OssService>();
    // 确保MinIO中的存储桶存在（不存在则创建）
    await oss.EnsureBucketExistsAsync();
}

// 映射MVC控制器路由（传统Controller/Action路由）
app.MapControllers();

// 启动Web应用
app.Run();