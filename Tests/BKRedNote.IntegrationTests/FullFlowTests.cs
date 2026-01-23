using System.Net.Http.Json;
using System.Net.Http.Headers;
using BKRedNote.IntegrationTests.Fixtures;
using FluentAssertions; // 断言库，提供更自然、易读的验证语法
using System.Text.Json.Nodes; // 处理动态JSON返回值（适配不同的返回结构）

namespace BKRedNote.IntegrationTests;

/// <summary>
/// 微服务全流程集成测试类：验证用户「注册→登录→发布笔记」的完整业务链路
/// IClassFixture<AppHostFixture>：xUnit特性，标记该测试类共享一个AppHostFixture实例
/// 作用：整个测试类的所有测试方法复用同一个微服务集群环境，避免重复启动/销毁，提升测试效率
/// </summary>
public class FullFlowTests : IClassFixture<AppHostFixture>
{
    // 注入的测试夹具实例（包含已启动的微服务集群和HttpClient创建能力）
    private readonly AppHostFixture _fixture;

    /// <summary>
    /// 构造函数：xUnit自动注入AppHostFixture实例（依赖注入）
    /// 夹具的InitializeAsync会在构造函数执行后、测试方法执行前自动调用（启动集群）
    /// </summary>
    /// <param name="fixture">预初始化的微服务集群夹具</param>
    public FullFlowTests(AppHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// 核心测试用例：验证用户能完成「注册→登录→发布笔记」的全流程
    /// [Fact]：xUnit标记这是一个测试方法，会被测试运行器自动执行
    /// 方法命名规范：[被测场景]_Should_[预期结果]_When_[条件]（清晰表达测试意图）
    /// </summary>
    [Fact]
    public async Task User_Should_Be_Able_To_Register_Login_And_PostNote()
    {
        // 0. 初始化：创建访问网关的HttpClient（由Fixture封装，自动指向测试环境的网关服务）
        var client = _fixture.CreateGatewayClient();

        // 生成唯一测试数据：避免并发测试/重复执行时的数据冲突（核心保障测试独立性）
        var uniqueSuffix = Guid.NewGuid().ToString().Substring(0, 6); // 6位唯一字符串，用于笔记标题
        var mobile = "138" + new Random().Next(10000000, 99999999); // 生成11位随机手机号（138开头）
        var password = "Password123!"; // 符合密码复杂度的测试密码（适配后端校验规则）

        // ==========================================
        // 第一步：用户注册（调用Identity Service的注册接口）
        // ==========================================
        // PostAsJsonAsync：自动将匿名对象序列化为JSON，发送POST请求到网关的注册接口
        // 网关会路由请求到Identity Service（身份服务）
        var registerRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            Mobile = mobile,
            Password = password
        });

        // 断言：注册请求必须返回2xx成功状态码（否则测试失败）
        // EnsureSuccessStatusCode：如果状态码不是2xx，会抛出HttpRequestException
        registerRes.EnsureSuccessStatusCode();

        // ==========================================
        // 第二步：用户登录（调用Identity Service的登录接口）
        // ==========================================
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new
        {
            Mobile = mobile,
            Password = password
        });

        // 断言：登录请求必须成功
        loginRes.EnsureSuccessStatusCode();

        // 读取登录返回的JSON数据（JsonObject适配动态结构，无需定义DTO）
        var loginData = await loginRes.Content.ReadFromJsonAsync<JsonObject>();

        // 提取JWT Token：需根据后端实际返回结构调整（关键！）
        // 假设后端返回结构：{ "isSuccess": true, "data": { "accessToken": "xxx" } }
        // 如果结构是 { "code": 200, "data": { "data": { "accessToken": "xxx" } } }，需改为 loginData?["data"]?["data"]?["accessToken"]
        var token = loginData?["data"]?["accessToken"]?.GetValue<string>();

        // FluentAssertions断言：登录必须返回非空的Token（失败时提示自定义消息，便于排查）
        token.Should().NotBeNullOrEmpty("登录接口应该返回有效的JWT Token");

        // ==========================================
        // 第三步：发布笔记（调用Content Service的发布接口）
        // ==========================================
        // 设置请求头：携带JWT Token进行身份认证（符合Bearer Token规范）
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 构造发布笔记的请求体（适配Content Service的接口参数）
        var notePayload = new
        {
            Title = $"Integration Test Note {uniqueSuffix}", // 唯一标题，便于后续验证
            Content = "This is a test note created by integration test.", // 测试内容
            CoverImage = "https://picsum.photos/600/800", // 模拟封面图（第三方测试图片接口）
            Images = new[] { "https://picsum.photos/600/800" } // 模拟笔记图片列表
        };

        // 发送发布笔记的POST请求（网关路由到Content Service）
        var postRes = await client.PostAsJsonAsync("/api/note", notePayload);

        // 断言：发布笔记请求返回200 OK（可根据实际业务调整为201 Created）
        postRes.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // 读取发布笔记的返回数据，提取笔记ID（用于后续验证）
        var postData = await postRes.Content.ReadFromJsonAsync<JsonObject>();
        // 注意：需根据后端实际返回结构调整路径（比如 data.id / data.noteId）
        var noteId = postData?["data"]?["noteId"]?.ToString();

        // 可选断言：验证笔记ID非空（确认笔记成功创建）
        // noteId.Should().NotBeNullOrEmpty("发布笔记应该返回有效的笔记ID");

        // ==========================================
        // 第四步：（可选）验证搜索功能（调用Search Service）
        // ==========================================
        // 关键：搜索功能通常基于异步消息（如RabbitMQ），需要等待消息消费完成
        // 简易方案：固定延迟2秒（生产级测试可监听消息队列/搜索索引状态）
        await Task.Delay(2000);

        // 发送搜索请求：根据唯一后缀搜索刚才发布的笔记
        var searchRes = await client.GetAsync($"/api/bff/search?q={uniqueSuffix}");
        // 断言：搜索请求必须成功
        searchRes.EnsureSuccessStatusCode();

        // 可选扩展：验证搜索结果包含刚才发布的笔记
        // var searchData = await searchRes.Content.ReadFromJsonAsync<JsonObject>();
        // var notes = searchData?["data"]?["items"]?.AsArray();
        // notes.Should().NotBeEmpty("搜索结果应该包含刚发布的测试笔记");
        // notes.Should().Contain(n => n?["title"]?.GetValue<string>() == notePayload.Title);
    }
}