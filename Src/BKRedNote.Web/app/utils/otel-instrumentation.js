import { NodeSDK } from '@opentelemetry/sdk-node';
import { getNodeAutoInstrumentations } from '@opentelemetry/auto-instrumentations-node';
import { OTLPTraceExporter } from '@opentelemetry/exporter-trace-otlp-http';

// =========================================================================
// 1. [核心修复] 解决 Aspire 与 Node.js SDK 的配置冲突
// =========================================================================
// Aspire 默认注入的间隔是 1000ms，而 Node SDK 默认超时是 30000ms。
// 规则要求：Interval >= Timeout。
// 所以我们必须手动覆盖环境变量，强制将超时时间设为 500ms，以满足条件。
process.env.OTEL_METRIC_EXPORT_INTERVAL = '1000';
process.env.OTEL_METRIC_EXPORT_TIMEOUT = '500';

// =========================================================================
// 2. 动态计算 Trace 上报地址
// =========================================================================
// Aspire 注入的基础地址通常是 http://localhost:4318
const rawEndpoint = process.env.OTEL_EXPORTER_OTLP_ENDPOINT || 'http://localhost:4318';

// JS 的 HTTP Exporter 需要完整的路径 (/v1/traces)，而 Aspire 有时只给根路径
const traceUrl = rawEndpoint.endsWith('/v1/traces')
    ? rawEndpoint
    : `${rawEndpoint}/v1/traces`;

console.log(`[OTEL] 初始化中... 目标地址: ${traceUrl}`);

// =========================================================================
// 3. 初始化 SDK
// =========================================================================
const sdk = new NodeSDK({
    serviceName: 'frontend-nuxt', // 在 Aspire Dashboard 显示的服务名称

    // 配置链路追踪导出器
    traceExporter: new OTLPTraceExporter({
        url: traceUrl,
    }),

    // 自动插桩配置
    instrumentations: [
        getNodeAutoInstrumentations({
            // [降噪] 禁用文件系统监控
            // Nuxt 在开发模式下会频繁读写文件，开启这个会产生海量无用日志
            '@opentelemetry/instrumentation-fs': { enabled: false },

            // [降噪] 如果觉得网络层日志太多，也可以禁用 net
            // '@opentelemetry/instrumentation-net': { enabled: false },

            // 确保 HTTP 请求被捕获
            '@opentelemetry/instrumentation-http': { enabled: true },
        }),
    ],
});

// =========================================================================
// 4. 启动与优雅退出
// =========================================================================
try {
    sdk.start();
    console.log('[OTEL] OpenTelemetry 启动成功。');
} catch (error) {
    console.error('[OTEL] 启动失败:', error);
}

// 监听进程退出信号，确保数据发送完毕
process.on('SIGTERM', () => {
    sdk.shutdown()
        .then(() => console.log('[OTEL] SDK 已关闭'))
        .catch((error) => console.error('[OTEL] 关闭时出错', error))
        .finally(() => process.exit(0));
});