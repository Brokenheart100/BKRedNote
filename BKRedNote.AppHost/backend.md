
---

### 一、 总体逻辑架构 (Logical Architecture)

我们将系统拆分为多个微服务，由 .NET Aspire 的 `AppHost` 统一编排。

#### 1. 架构分层

* **接入层 (Gateway)**: 负责路由、鉴权、限流、聚合。
* **业务服务层 (Services)**: 独立的领域服务（身份、内容、互动、搜索）。
* **异步处理层 (Workers)**: 负责耗时任务（图片处理、视频转码、ES同步、缓存预热）。
* **基础设施层 (Infra)**: 数据库、缓存、消息队列、对象存储、搜索引擎。

#### 2. 服务拓扑图 (Aspire Model)

```mermaid
graph TD
    User(Client) --> Gateway[YARP Gateway]

    subgraph "Aspire AppHost Orchestration"
        Gateway --> IdentitySvc[Identity Service]
        Gateway --> ContentSvc[Content Service]
        Gateway --> SocialSvc[Social Service]
        Gateway --> SearchSvc[Search Service]

        ContentSvc --> MQ[RabbitMQ]
        SocialSvc --> MQ
      
        MQ --> BackgroundWorker[Async Worker]
    end

    subgraph "Data Persistence"
        IdentitySvc --> PG_Auth[(PostgreSQL)]
        ContentSvc --> PG_Content[(PostgreSQL)]
        ContentSvc --> Mongo_Rich[(MongoDB - RichText)]
        SocialSvc --> Redis_Cluster[(Redis)]
        SearchSvc --> ES[(Elasticsearch)]
        BackgroundWorker --> OSS[(MinIO/S3)]
    end
```

---

### 二、 详细技术栈与库选型 (Libraries & Stack)

这是构建企业级 .NET 系统最推荐的“黄金组合”。

| 模块         | 技术点     | 推荐库 / 组件                            | 理由                                                |
| :----------- | :--------- | :--------------------------------------- | :-------------------------------------------------- |
| **编排**     | 云原生编排 | **.NET Aspire (8.0/9.0)**                | 微软官方方案，统一管理配置、发现、遥测。            |
| **网关**     | 反向代理   | **YARP (Yet Another Reverse Proxy)**     | 高性能，支持热重载，易于定制鉴权逻辑。              |
| **通信**     | API 协议   | ASP.NET Core WebAPI (Minimal APIs)       | 轻量、高性能。                                      |
| **通信**     | 内部 RPC   | **gRPC**                                 | 服务间高效通信（如：Gateway聚合数据时调用各服务）。 |
| **消息总线** | 异步解耦   | **MassTransit** (+ RabbitMQ)             | .NET 届最强 MQ 抽象库，支持 Saga、重试、延迟队列。  |
| **数据库**   | ORM        | **EF Core 8/9**                          | 生产力首选，配合 Code First。                       |
| **数据库**   | 微 ORM     | **Dapper**                               | 用于复杂的联表查询或极致性能场景（如 Feed 流）。    |
| **验证**     | 参数校验   | **FluentValidation**                     | 强类型校验规则，自动集成到 WebAPI。                 |
| **对象映射** | DTO 转换   | **Mapster**                              | 比 AutoMapper 性能更高，对 AOT 友好。               |
| **鉴权**     | Auth       | **OpenIddict** (或 JWT Bearer)           | 实现 OAuth2/OIDC 标准，企业级鉴权首选。             |
| **搜索**     | 全文检索   | **Elastic.Clients.Elasticsearch**        | 官方强类型客户端。                                  |
| **存储**     | 对象存储   | **AWS SDK for .NET** (连接 MinIO)        | S3 协议通用性最强。                                 |
| **容错**     | 熔断重试   | **Microsoft.Extensions.Http.Resilience** | 基于 Polly 的官方封装，防止服务雪崩。               |
| **API文档**  | 文档生成   | **Scalar** 或 **Swagger (Swashbuckle)**  | Scalar 是目前较新的高性能 UI 替代方案。             |

---

### 三、 核心微服务详细设计

#### 1. 网关服务 (Xhs.Gateway)

**职责**: 流量入口，统一鉴权，BFF (Backend for Frontend) 裁剪。

* **实现细节**:
  * **YARP Config**: 将 `/api/auth/*` 转发至 IdentityService，`/api/note/*` 转发至 ContentService。
  * **Global Auth Middleware**: 在网关层解析 JWT Token，将 UserID 注入到下游请求头 (`X-User-Id`)，下游服务不再重复解析 JWT，只信任网关。
  * **聚合 API**: 对于“笔记详情页”，需要同时获取“笔记内容（ContentSvc）”、“作者信息（IdentitySvc）”、“评论前3条（SocialSvc）”。使用 `.NET Aspire` 的服务发现，在 Gateway 写一个聚合 Controller，并发调用下游 gRPC 接口组装数据返回。

#### 2. 身份认证服务 (Xhs.Service.Identity)

**职责**: 用户注册、登录、OAuth、个人信息管理。

* **技术**: `OpenIddict` (Server 模式)。
* **数据库**: PostgreSQL (`AspNetUsers` 表)。
* **流程**:
  * 支持手机号/验证码登录。
  * 发放 AccessToken (短效) 和 RefreshToken (长效)。
  * **缓存**: 使用 Redis 缓存用户信息 (`user:profile:{id}`), 变更时失效缓存。

#### 3. 内容笔记服务 (Xhs.Service.Content)

**职责**: 笔记的 CRUD、发布、多媒体管理。

* **数据库设计**:
  * `Notes` (PG): ID, AuthorId, Title, CoverImage, Type(Video/Image), Status, CreatedAt.
  * `NoteDetails` (MongoDB): 存放富文本内容、图片列表详情、标签坐标。*原因：非结构化数据，且长度不可控。*
* **发布流程 (关键)**:
  1. 前端直传图片/视频到 OSS (MinIO)，拿到 `FileKey`。
  2. 前端提交笔记表单（含 `FileKey`）。
  3. ContentService 写入 DB (Status=Processing)。
  4. **MassTransit Publish**: `NoteCreatedEvent`。
* **查询**:
  * 普通详情：查 DB/Cache。
  * **Feed 流**: 这是一个复杂点。初期使用 **Pull 模型 (读扩散)**。
    * 查询 `Notes` 表，按时间倒序，关联 Redis 中的点赞数。
    * 后期优化：引入推荐算法服务，ContentService 只负责提供元数据。

#### 4. 社交互动服务 (Xhs.Service.Social)

**职责**: 点赞、收藏、关注、评论。**这是并发压力最大的服务**。

* **库**: `StackExchange.Redis`, `EF Core`.
* **高并发点赞实现 (Redis Write-Behind)**:
  1. **写**: 用户点赞 -> Lua 脚本写入 Redis。
     * Hash: `NoteStats:{NoteId}` -> `{ "Likes": +1 }`
     * Set: `UserLikes:{NoteId}` -> Add `UserId` (去重，防止重复点赞)
  2. **读**: 直接读 Redis 返回给前端。
  3. **持久化**:
     * Aspire 中运行一个 `Worker` (BackgroundService)。
     * 每 5 秒扫描一次 Redis 的脏数据，批量 Update 到 PostgreSQL 的 `Interactions` 表。
     * *目的*: 数据库只需要承受几秒一次的批量写，而不是每秒几千次的单点写。

#### 5. 搜索服务 (Xhs.Service.Search)

**职责**: 提供高性能的全文检索、标签聚合。

* **数据同步 (CDC)**:
  * 不要在 ContentService 代码里双写 ES，容易事务不一致。
  * **推荐方案**: 使用 **Debezium** (监听 PG 的 WAL 日志) -> Kafka/RabbitMQ -> SearchService 消费 -> 写入 Elasticsearch。
  * **简化方案 (Aspire Demo级)**: `NoteCreatedEvent` 被 SearchService 消费，写入 ES。
* **库**: `Elastic.Clients.Elasticsearch`。
* **分词**: ES 安装 `ik_max_word` 插件。

---

### 四、 代码结构与 Aspire 配置 (Implementation)

#### 1. 解决方案目录结构

```text
/Xhs.Solution
  ├── /Xhs.AppHost            # Aspire 编排项目 (启动项)
  ├── /Xhs.ServiceDefaults    # 共享配置 (Otel, HealthCheck, Resilience)
  ├── /Xhs.Gateway            # YARP 网关
  ├── /Xhs.Service.Identity   # 身份服务
  ├── /Xhs.Service.Content    # 内容服务
  ├── /Xhs.Service.Social     # 社交服务
  ├── /Xhs.Service.Search     # 搜索服务
  ├── /Xhs.Worker.Media       # 后台消费者 (处理视频/图片)
  └── /Xhs.Shared             # 共享 DTO, Constants, MassTransit Events
```

#### 2. Xhs.AppHost (Program.cs)

这是基础设施即代码 (IaC) 的体现。

```csharp
var builder = DistributedApplication.CreateBuilder(args);

// 1. 定义基础设施容器
var redis = builder.AddRedis("redis");
var rabbitmq = builder.AddRabbitMQ("messaging")
                      .WithManagementPlugin(); // 启用 RabbitMQ 管理界面
var postgres = builder.AddPostgres("postgres")
                      .WithPgAdmin();
var elastic = builder.AddElasticsearch("elasticsearch");
var minio = builder.AddMinio("minio"); // 需安装 Aspire.Hosting.Minio 扩展

// 2. 定义数据库 (自动创建 Database)
var identityDb = postgres.AddDatabase("identity-db");
var contentDb = postgres.AddDatabase("content-db");
var socialDb = postgres.AddDatabase("social-db");

// 3. 注册微服务
var identitySvc = builder.AddProject<Projects.Xhs_Service_Identity>("identity-svc")
    .WithReference(identityDb)
    .WithReference(redis);

var socialSvc = builder.AddProject<Projects.Xhs_Service_Social>("social-svc")
    .WithReference(socialDb)
    .WithReference(redis)
    .WithReference(rabbitmq);

var contentSvc = builder.AddProject<Projects.Xhs_Service_Content>("content-svc")
    .WithReference(contentDb)
    .WithReference(minio)
    .WithReference(rabbitmq)
    .WithReference(socialSvc); // 允许直接通信(如gRPC)或通过Gateway

var searchSvc = builder.AddProject<Projects.Xhs_Service_Search>("search-svc")
    .WithReference(elastic)
    .WithReference(rabbitmq); // 消费消息同步索引

// 4. 注册后台 Worker
builder.AddProject<Projects.Xhs_Worker_Media>("media-worker")
    .WithReference(minio)
    .WithReference(rabbitmq);

// 5. 注册网关 (前端只连它)
var gateway = builder.AddProject<Projects.Xhs_Gateway>("gateway")
    .WithReference(identitySvc)
    .WithReference(contentSvc)
    .WithReference(socialSvc)
    .WithReference(searchSvc);

// 6. 注册前端 (Vue)
// 假设前端在 "../Xhs.Web" 目录，使用 npm run dev 启动
builder.AddNpmApp("frontend", "../Xhs.Web")
    .WithReference(gateway) // 将网关地址注入到前端的环境变量
    .WithHttpEndpoint(env: "PORT");

builder.Build().Run();
```

---

### 五、 核心业务代码片段示例

#### 1. 异步解耦：MassTransit 配置 (ServiceDefaults)

在 `Xhs.ServiceDefaults` 中封装，所有服务通用。

```csharp
public static IHostApplicationBuilder AddEventBus(this IHostApplicationBuilder builder)
{
    builder.Services.AddMassTransit(x =>
    {
        x.SetKebabCaseEndpointNameFormatter();
      
        // 自动发现当前程序集中的 Consumer
        x.AddConsumers(Assembly.GetEntryAssembly());

        x.UsingRabbitMq((context, cfg) =>
        {
            // 从 Aspire 注入的连接字符串获取配置
            var connStr = builder.Configuration.GetConnectionString("messaging");
            cfg.Host(connStr);
            cfg.ConfigureEndpoints(context);
        });
    });
    return builder;
}
```

#### 2. 内容发布 (Content Service)

```csharp
// Endpoint
app.MapPost("/notes", async (CreateNoteDto dto, ITopicProducer<NoteCreatedEvent> producer, NoteDbContext db) => 
{
    // 1. 保存到 DB
    var note = dto.ToEntity();
    note.Status = NoteStatus.Processing; 
    db.Notes.Add(note);
    await db.SaveChangesAsync();

    // 2. 发送消息 (不阻塞 API 返回)
    // 消费者负责：各种图片压缩、审核、同步ES
    await producer.Produce(new NoteCreatedEvent(note.Id, note.Title, note.ImageKeys));

    return Results.Ok(note.Id);
});
```

#### 3. 搜索同步消费者 (Search Service)

```csharp
public class NoteCreatedConsumer : IConsumer<NoteCreatedEvent>
{
    private readonly ElasticsearchClient _client;

    public async Task Consume(ConsumeContext<NoteCreatedEvent> context)
    {
        var msg = context.Message;
      
        var doc = new NoteIndexModel 
        { 
            Id = msg.Id, 
            Title = msg.Title,
            Suggest = new CompletionField { Input = new[] { msg.Title } } // 自动补全
        };

        await _client.IndexAsync(doc, "notes-index");
    }
}
```

### 六、 企业级部署方案

1. **容器化**: Aspire 自动生成 Dockerfile。
2. **K8s 部署**: 使用 `Aspir8` 工具。
   ```bash
   dotnet tool install -g aspirate
   cd Xhs.AppHost
   aspirate generate # 生成 k8s manifest 和 kustomize 文件
   aspirate apply    # 部署到集群
   ```
3. **CI/CD**: GitHub Actions 中构建每个 Service 的 Docker 镜像，推送到 ACR/Harbor，然后更新 K8s Deployment。

### 总结

这套架构利用 **.NET Aspire** 解决了微服务中最头疼的“怎么把它们连起来”的问题。

* **高性能**: YARP + gRPC + Redis 缓冲写入。
* **高可用**: RabbitMQ 异步削峰，Polly 熔断保护。
* **可维护**: 结构化日志 + OpenTelemetry 全链路追踪（Aspire 自带 Dashboard 简直是神器）。
