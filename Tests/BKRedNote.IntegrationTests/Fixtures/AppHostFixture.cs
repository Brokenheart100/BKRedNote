using Aspire.Hosting;
using Aspire.Hosting.Testing;

// 命名空间：按项目目录结构划分，归类集成测试的Fixture（测试夹具）
namespace BKRedNote.IntegrationTests.Fixtures;

/// <summary>
/// .NET Aspire 微服务集群的集成测试夹具（Test Fixture）
/// 作用：统一管理集成测试的微服务环境生命周期（初始化启动/测试后清理）
/// 实现 IAsyncLifetime 接口：提供异步的初始化和销毁方法，适配xUnit等测试框架的生命周期管理
/// </summary>
public class AppHostFixture : IAsyncLifetime
{
    /// <summary>
    /// 表示整个Aspire分布式应用集群的实例
    /// 包含所有微服务、容器化资源（Redis/Postgres等）的运行状态和管理能力
    /// null! 表示：此字段会在InitializeAsync中初始化，非空（消除空值警告）
    /// </summary>
    public DistributedApplication App { get; private set; } = null!;

    /// <summary>
    /// 创建用于访问网关（Gateway）服务的HttpClient实例
    /// 集成测试中通过该Client调用网关暴露的接口，测试整个微服务链路
    /// </summary>
    /// <returns>预配置的HttpClient（自动指向测试环境中运行的Gateway服务）</returns>
    public HttpClient CreateGatewayClient()
    {
        // 关键注意点："gateway" 必须与 AppHost.cs 中 builder.AddProject<GatewayProject>("gateway") 的名称完全一致
        // Aspire会根据这个名称自动解析服务地址，创建可直接调用的HttpClient
        return App.CreateHttpClient("gateway");
    }

    /// <summary>
    /// 【异步初始化】测试开始前启动整个Aspire微服务集群
    /// IAsyncLifetime接口的核心方法，测试框架会在执行测试用例前自动调用
    /// </summary>
    public async Task InitializeAsync()
    {
        // [修复] 直接调用，不传任何参数
        // 泛型 <Projects.BKRedNote_AppHost> 已经告诉了 Aspire 入口程序集在哪里
        var appBuilder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.BKRedNote_AppHost>();

        App = await appBuilder.BuildAsync();

        await App.StartAsync();

        // 预热等待，确保容器（Postgres/Redis/RabbitMQ）完全启动
        await Task.Delay(5000);
    }
    /// <summary>
    /// 【异步清理】测试结束后销毁整个微服务集群
    /// IAsyncLifetime接口的核心方法，测试框架会在测试用例执行完成后自动调用
    /// </summary>
    public async Task DisposeAsync()
    {
        // 判空保护：避免App未初始化时调用Dispose导致空引用异常
        if (App != null)
        {
            // 销毁应用实例：自动停止所有微服务、删除容器、释放端口/资源
            await App.DisposeAsync();
        }
    }
}