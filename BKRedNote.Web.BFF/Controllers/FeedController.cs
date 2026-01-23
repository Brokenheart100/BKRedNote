using BKRedNote.Shared.Models;
using BKRedNote.Web.BFF.Apis;    // Refit 接口
using BKRedNote.Web.BFF.Mappers; // Mapperly 映射器
using BKRedNote.Web.BFF.Models;  // ViewModels
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BKRedNote.Web.BFF.Controllers;

[ApiController]
[Route("api/bff")]
public class FeedController : ControllerBase
{
    private readonly IContentApi _contentApi;
    private readonly ISocialApi _socialApi;
    private readonly ISearchApi _searchApi; // [新增]
    private readonly ILogger<FeedController> _logger;

    public FeedController(
        IContentApi contentApi,
        ISocialApi socialApi,
        ISearchApi searchApi, // [新增]
        ILogger<FeedController> logger)
    {
        _contentApi = contentApi;
        _socialApi = socialApi;
        _searchApi = searchApi; // [新增]
        _logger = logger;
    }

    /// <summary>
    /// 获取首页瀑布流 (聚合 Content + Social)
    /// </summary>
    [HttpGet("feed")]
    [AllowAnonymous]
    public async Task<Result<List<FeedItemViewModel>>> GetFeed([FromQuery] int page = 1)
    {
        var notesResponse = await _contentApi.GetFeedAsync(page);

        if (notesResponse == null || !notesResponse.IsSuccess || notesResponse.Data == null)
        {
            return Result<List<FeedItemViewModel>>.Success([]);
        }

        var notes = notesResponse.Data;

        // 调用聚合逻辑
        var socialMap = await EnrichWithSocialStatus(notes);

        var viewModelList = notes
            .Select(note => note.ToViewModel(socialMap))
            .ToList();

        return Result<List<FeedItemViewModel>>.Success(viewModelList);
    }

    /// <summary>
    /// [新增] 搜索笔记 (聚合 Search + Social)
    /// </summary>
    [HttpGet("search")]
    [AllowAnonymous]
    public async Task<Result<List<FeedItemViewModel>>> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q)) return Result<List<FeedItemViewModel>>.Success([]);

        // 1. 调用搜索服务
        var searchRes = await _searchApi.SearchNotesAsync(q);

        if (!searchRes.IsSuccess || searchRes.Data == null)
        {
            return Result<List<FeedItemViewModel>>.Success([]);
        }

        var notes = searchRes.Data;

        // 2. 调用聚合逻辑 (复用)
        var socialMap = await EnrichWithSocialStatus(notes);

        // 3. 映射返回
        var viewModelList = notes
            .Select(note => note.ToViewModel(socialMap))
            .ToList();

        return Result<List<FeedItemViewModel>>.Success(viewModelList);
    }

    /// <summary>
    /// 获取笔记详情 (聚合 Content + Social)
    /// </summary>
    [HttpGet("note/{id}")]
    [AllowAnonymous]
    public async Task<Result<NoteDetailViewModel>> GetNoteDetail(string id)
    {
        var noteRes = await _contentApi.GetNoteDetailAsync(id);

        if (noteRes == null || !noteRes.IsSuccess || noteRes.Data == null)
        {
            return Result<NoteDetailViewModel>.Failure("笔记不存在", 404);
        }

        var note = noteRes.Data;
        var isLiked = false;
        var likeCount = note.LikeCount;

        var userIdStr = GetCurrentUserId();
        var token = Request.Headers["Authorization"].ToString();

        if (!string.IsNullOrEmpty(userIdStr))
        {
            try
            {
                var socialRes = await _socialApi.GetBatchStatusAsync(
                    new { TargetIds = new[] { id } },
                    userIdStr,
                    token
                );

                if (socialRes.IsSuccess && socialRes.Data != null && socialRes.Data.TryGetValue(id, out var state))
                {
                    isLiked = state.IsLiked;
                    likeCount = state.Count;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "BFF 获取详情页点赞状态失败");
            }
        }

        var vm = new NoteDetailViewModel
        {
            Id = note.Id.ToString(),
            Title = note.Title,
            Content = note.Content,
            CoverImage = note.CoverImage,
            ImageUrls = note.ImageUrls,
            AuthorName = note.AuthorName,
            AuthorAvatar = note.AuthorAvatar,
            LikeCount = likeCount,
            IsLiked = isLiked,
            CreatedAt = note.CreatedAt
        };

        return Result<NoteDetailViewModel>.Success(vm);
    }

    // --- 私有辅助方法 ---

    // 聚合点赞状态的核心逻辑 (提取出来复用)
    private async Task<Dictionary<string, InteractionStateDto>> EnrichWithSocialStatus(List<NoteDto> notes)
    {
        Dictionary<string, InteractionStateDto> socialMap = new();

        var userIdStr = GetCurrentUserId();
        // 如果没登录或者没数据，直接返回空字典
        if (string.IsNullOrEmpty(userIdStr) || notes.Count == 0) return socialMap;

        var token = Request.Headers["Authorization"].ToString();

        try
        {
            var targetIds = notes.Select(n => n.Id.ToString()).ToList();

            var socialRes = await _socialApi.GetBatchStatusAsync(
                new { TargetIds = targetIds },
                userIdStr,
                token
            );

            if (socialRes.IsSuccess && socialRes.Data != null)
            {
                socialMap = socialRes.Data;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "BFF 调用 Social Service 失败，降级为默认状态");
        }

        return socialMap;
    }

    private string? GetCurrentUserId()
    {
        if (Request.Headers.TryGetValue("X-User-Id", out var headerId))
        {
            return headerId.ToString();
        }
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
    }
}