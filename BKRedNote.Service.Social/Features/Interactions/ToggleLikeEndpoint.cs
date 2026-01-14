using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using System.Security.Claims;
using BKRedNote.Service.Social.Services;
using BKRedNote.Shared.Models;
using Microsoft.AspNetCore.Authorization;

namespace BKRedNote.Service.Social.Features.Interactions;

// 1. 定义请求 DTO
public record ToggleLikeRequest(string TargetId);

public static class ToggleLikeEndpoint
{
    // 2. 修改路由：去掉 {targetId}，只保留基础路径
    [WolverinePost("/api/social/like")]
    [Authorize]
    public static async Task<Result<bool>> Handle(
        // 3. 接收 DTO (Wolverine 会自动从 JSON Body 反序列化它)
        ToggleLikeRequest request,

        ClaimsPrincipal user,
        InteractionRepository repo,
        ILogger<InteractionRepository> logger)
    {
        // 从对象取值
        string targetId = request.TargetId;

        // --- 以下逻辑不变 ---

        if (!long.TryParse(targetId, out var tId))
        {
            return Result<bool>.Failure($"Invalid Target ID: {targetId}");
        }

        var userIdStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? user.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdStr) || !long.TryParse(userIdStr, out var userId))
        {
            return Result<bool>.Failure("User ID invalid", 401);
        }

        // type = 0 (点赞)
        var isLiked = await repo.ToggleInteractionAsync(userId, tId, 0);

        return Result<bool>.Success(isLiked);
    }
}