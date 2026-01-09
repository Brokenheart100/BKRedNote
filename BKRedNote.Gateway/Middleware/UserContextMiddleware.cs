using System.Security.Claims;

namespace BKRedNote.Gateway.Middleware;

public class UserContextMiddleware
{
    private readonly RequestDelegate _next;
    // 1. 注入 Logger
    private readonly ILogger<UserContextMiddleware> _logger;

    public UserContextMiddleware(RequestDelegate next, ILogger<UserContextMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var user = context.User;
        var isAuth = user?.Identity?.IsAuthenticated ?? false;

        // 使用结构化日志 (使用 {} 占位符，而不是字符串拼接)
        _logger.LogInformation("网关收到请求: {Method} {Path}, 认证状态: {IsAuth}",
            context.Request.Method, context.Request.Path, isAuth);

        if (isAuth)
        {
            var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? user.FindFirst("sub")?.Value;

            if (!string.IsNullOrEmpty(userId))
            {
                // LogDebug 仅在调试时显示，生产环境不显示
                _logger.LogDebug("✅ 提取到 UserID: {UserId}", userId);
                context.Request.Headers["X-User-Id"] = userId;
            }
            else
            {
                _logger.LogWarning("⚠️ 认证通过但未找到 UserID Claim");
            }
        }
        else
        {
            // 只有当由 Authorization 头但验证失败时才记录警告
            if (context.Request.Headers.ContainsKey("Authorization"))
            {
                _logger.LogWarning("❌ 请求携带了 Token 但验证失败 (401)");
            }
        }

        await _next(context);
    }
}