using BKRedNote.Shared.Models;
using BKRedNote.Web.BFF.Controllers;
using BKRedNote.Web.BFF.Models;
using Refit;

namespace BKRedNote.Web.BFF.Apis;

// Src/BKRedNote.Web.BFF/Apis/ISocialApi.cs
public interface ISocialApi
{
    [Post("/api/social/status/batch")]
    Task<Result<Dictionary<string, InteractionStateDto>>> GetBatchStatusAsync(
        [Body] object request,
        [Header("X-User-Id")] string userId,
        [Header("Authorization")] string? token // [关键] 用于透传 Bearer Token
    );
}