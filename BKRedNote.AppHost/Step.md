这是一份基于 **.NET Aspire** 的企业级小红书竞品后端详细实现路线图。我将开发过程划分为 **六个阶段**，从基础设施搭建到高并发业务实现，由浅入深。

---

### 第一阶段：基础设施与 Aspire 编排脚手架搭建

**目标**：建立可运行的微服务“骨架”，打通服务发现与可观测性。

1. **创建解决方案**

   * 创建 `Xhs.Solution`。
   * 创建 `Xhs.AppHost` (Aspire 宿主项目)。
   * 创建 `Xhs.ServiceDefaults` (包含 OpenTelemetry、HealthChecks、Resilience 配置)。
2. **配置 AppHost 资源编排**

   * 在 `Program.cs` 中添加基础设施容器：
     * **PostgreSQL**: `builder.AddPostgres("postgres").WithPgAdmin()`
     * **Redis**: `builder.AddRedis("redis").WithRedisCommander()`
     * **RabbitMQ**: `builder.AddRabbitMQ("messaging").WithManagementPlugin()`
   * *产出*: 运行 F5，能在 Aspire Dashboard 中看到这三个容器启动并正常运行。
3. **搭建共享类库 (Shared Kernel)**

   * 创建 `Xhs.Shared` 类库。
   * **定义 DTOs**: 基础的 `ApiResponse<T>`, `PagedResult<T>`。
   * **定义 Events**: 跨服务集成的事件接口，如 `NoteCreatedEvent`。
   * **工具类**: 封装 `SnowflakeIdGenerator` (雪花算法 ID 生成器)，这对分库分表很重要。

---

### 第二阶段：用户身份与 API 网关 (Auth & Gateway)

**目标**：实现用户注册登录，并建立统一的流量入口。

1. **Identity Service (认证服务)**

   * **ORM 配置**: 使用 **EF Core** (Code First) 建立 `Users` 表 (Id, Mobile, PasswordHash, Avatar, Bio)。
   * **鉴权实现**:
     * 引入 `System.IdentityModel.Tokens.Jwt`。
     * 实现 **双 Token 机制**：`AccessToken` (15分钟) + `RefreshToken` (7天，存 Redis)。
     * 提供 API: `/auth/login` (手机号+验证码/密码), `/auth/refresh`.
   * **安全**: 密码使用 `BCrypt.Net-Next` 进行哈希存储。
2. **YARP Gateway (网关)**

   * 创建 `Xhs.Gateway` WebAPI 项目。
   * 引入 `Yarp.ReverseProxy`。
   * **配置路由**:
     ```json
     "Routes": {
       "auth-route": {
         "ClusterId": "identity-cluster",
         "Match": { "Path": "/api/auth/{**catch-all}" }
       }
     },
     "Clusters": {
       "identity-cluster": {
         "Destinations": { "d1": { "Address": "https+http://identity-service" } }
       }
     }
     ```
   * **统一鉴权中间件**: 在 YARP 转发前，编写 Middleware 解析 `Authorization` 头，验证 JWT 有效性，并将 `UserId` 放入 Header (`X-User-Id`) 传给下游。

---

### 第三阶段：核心内容业务与 OSS 集成 (Content Core)

**目标**：实现笔记的发布、存储和展示（CRUD）。

1. **对象存储集成 (MinIO/S3)**

   * 在 `AppHost` 中添加 MinIO 容器。
   * **前端直传策略**:
     * 后端不直接接收文件流（浪费流量）。
     * 实现接口 `GET /oss/presigned-url`: 后端生成一个有时效的 PUT URL 返回给前端。
     * 前端直接 PUT 文件到 MinIO。
2. **Content Service (笔记服务)**

   * **数据库设计**:
     * PostgreSQL: `Notes` 表 (存储标题、封面图URL、状态、作者ID)。
     * MongoDB (可选，或 PG 的 JSONB 列): `NoteDetails` 表 (存储富文本 JSON 结构、视频源地址列表)。
   * **发布逻辑**:
     * 接收前端提交的 `file_key` 和文本。
     * 写入数据库，状态设为 `AuditPending` (待审核)。
     * **发送消息**: 使用 `MassTransit` 发布 `NoteCreatedEvent`。
3. **Media Worker (后台消费者)**

   * 创建 `Xhs.Worker.Media` (Worker Service)。
   * **消费消息**: 订阅 `NoteCreatedEvent`。
   * **图像处理**: 使用 `SkiaSharp` 对封面图进行裁剪、压缩、生成 WebP。
   * **视频处理**: 调用 `FFmpeg` (通过 `Xabe.FFmpeg` 库) 截取视频首帧作为封面，提取视频时长。
   * 处理完成后，更新数据库状态为 `Published`。

---

### 第四阶段：高并发互动系统 (Social & Interaction)

**目标**：解决“点赞/关注”产生的高并发写压力。

1. **Social Service (社交服务)**

   * 引入 `StackExchange.Redis`。
   * **点赞 API**:
     * 不直接写库。
     * **Lua 脚本原子操作**:
       * 判断用户是否已点赞 (Redis Set: `Start:UserLikes:{NoteId}`).
       * 如果是，返回错误；如果否，Add 到 Set，并 Incr Redis Hash (`Stat:Note:{NoteId}:Likes`).
   * **查询状态 API**:
     * `BatchGetLikeStatus(List<long> noteIds)`: 批量查询 Redis Bitmap/Set，返回当前用户对这批笔记的点赞状态。
2. **数据落库策略 (Write-Behind)**

   * 在 `Social Service` 中启用一个 `BackgroundService`。
   * **定时任务**: 每 5-10 秒。
   * **逻辑**: 扫描 Redis 中发生变化的 Key，批量将计数值 Update 到 PostgreSQL 的 `NoteStats` 表，将点赞关系 Insert 到 `UserInteractions` 表。

---

### 第五阶段：搜索与 Feed 流 (Search & Discovery)

**目标**：实现全文检索和首页推荐流。

1. **Search Service (搜索服务)**

   * 集成 **Elasticsearch** (通过 `Elastic.Clients.Elasticsearch`)。
   * **索引同步**:
     * 消费 `NoteCreatedEvent` (新增)。
     * 消费 `NoteUpdatedEvent` (修改)。
     * 消费 `NoteDeletedEvent` (删除)。
     * *进阶*: 如果数据量大，引入 **Debezium** + **Kafka Connect** 做 CDC 同步。
   * **搜索实现**:
     * 使用 `MultiMatch` 查询 Title 和 Description。
     * 使用 `FunctionScore` 将 `LikeCount` (点赞数) 作为加权因子，实现“热度+相关度”混合排序。
2. **首页 Feed 流 (聚合)**

   * 在 `Content Service` 或独立的 `Recommendation Service` 实现。
   * **简单策略 (V1)**: 读数据库，按 `CreatedAt` 倒序 + 分页。
   * **数据组装 (BFF模式)**:
     * 拿到 Note List 后。
     * **gRPC 并行调用**:
       * -> `IdentityService` 获取作者头像/昵称。
       * -> `SocialService` 获取当前用户是否点赞了这些笔记。
     * 组装成完整的 ViewModel 返回给前端。

---

### 第六阶段：运维、监控与部署 (Ops & Observability)

**目标**：让系统具备生产级能力。

1. **完善可观测性**

   * 在 `ServiceDefaults` 中配置 OpenTelemetry。
   * **Metrics**: 监控 API 的 QPS、Latency (P95, P99)。
   * **Tracing**: 确保从 Gateway -> Content -> Redis -> DB 的链路 ID (TraceId) 是贯通的。
   * 接入 **Prometheus** 和 **Grafana** (Aspire Dashboard 开发环境够用，生产环境需导出数据)。
2. **部署准备**

   * **Docker化**: Aspire 会为每个项目自动生成 Dockerfile (或者使用 .NET SDK 的 Container Build)。
   * **Kubernetes Manifest 生成**:
     * 安装工具: `dotnet tool install -g aspirate`
     * 运行: `aspirate generate`
     * 它会读取 AppHost 的模型，生成对应的 K8s Deployment, Service, ConfigMap 以及 Redis/PG 的 StatefulSet 配置。
3. **CI/CD 流水线**

   * GitHub Actions 脚本：
     * Checkout 代码。
     * 运行单元测试 (`xUnit`)。
     * `dotnet publish` 构建镜像并推送到 Docker Registry。
     * 使用 `kubectl set image` 更新集群。

---

### 总结：关键技术点 CheckList

* [ ] **通信**: 外部 HTTP (Restful), 内部 gRPC, 异步 MassTransit.
* [ ] **数据库**: EF Core (Postgres), Redis (缓存+计数), Elasticsearch (搜索).
* [ ] **网关**: YARP (反向代理+鉴权).
* [ ] **编排**: .NET Aspire (服务发现+环境注入).
* [ ] **性能**:
  * Redis Lua 脚本处理点赞。
  * YARP 链接池复用。
  * PostgreSQL 分区表 (针对日志/点赞记录)。
  * 静态资源 CDN (MinIO 前置 CDN)。

按照此路线图执行，你将得到一个结构清晰、技术前沿且具备横向扩展能力的企业级 .NET 后端系统。
