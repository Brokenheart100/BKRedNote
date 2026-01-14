using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using System.Security.Claims;
using BKRedNote.Service.Social.Services;
using BKRedNote.Shared.Models;
using Microsoft.AspNetCore.Authorization;

namespace BKRedNote.Service.Social.Features.Interactions;

public record BatchStatusRequest(List<string> TargetIds);
public record InteractionStateDto(bool IsLiked, int Count);
public static class GetBatchStatusEndpoint
{
    [WolverinePost("/api/social/status/batch")]
    [Authorize]
    public static async Task<Result<Dictionary<string, InteractionStateDto>>> Handle(
        BatchStatusRequest request,
        ClaimsPrincipal user,
        InteractionRepository repo) 
    {
        var userIdStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? user.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdStr) || !long.TryParse(userIdStr, out var userId))
            return Result<Dictionary<string, InteractionStateDto>>.Failure("User invalid", 401);

        var longIds = new List<long>();
        foreach (var id in request.TargetIds)
        {
            if (long.TryParse(id, out var l)) longIds.Add(l);
        }

        // 调用 Repository
        var statusDict = await repo.GetBatchLikeStatusAsync(userId, longIds);

        // 转换为 DTO
        var result = statusDict.ToDictionary(
            k => k.Key.ToString(),
            v => new InteractionStateDto(v.Value.IsLiked, (int)v.Value.Count)
        );

        return Result<Dictionary<string, InteractionStateDto>>.Success(result);
    }
}