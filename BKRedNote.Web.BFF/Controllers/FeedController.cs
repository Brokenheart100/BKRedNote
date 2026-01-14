using BKRedNote.Shared.Models;
using BKRedNote.Web.BFF.Models;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;

namespace BKRedNote.Web.BFF.Controllers;

public record InteractionStateDto(bool IsLiked, int Count);

[ApiController]
[Route("api/bff")]
public class FeedController : ControllerBase
{
    private readonly IHttpClientFactory _clientFactory;
    private readonly ILogger<FeedController> _logger;

    public FeedController(IHttpClientFactory clientFactory, ILogger<FeedController> logger)
    {
        _clientFactory = clientFactory;
        _logger = logger;
    }

    [HttpGet("feed")]
    public async Task<Result<List<FeedItemViewModel>>> GetFeed([FromQuery] int page = 1)
    {
        // 1. 获取 Content Service 客户端 (Aspire 服务发现)
        var contentClient = _clientFactory.CreateClient("content-client");

        // 2. 调用 Content Service 获取笔记列表
        var notesResponse = await contentClient.GetFromJsonAsync<Result<List<NoteDto>>>($"/api/note/feed?page={page}");

        if (notesResponse == null || !notesResponse.IsSuccess || notesResponse.Data == null || notesResponse.Data.Count == 0)
        {
            return Result<List<FeedItemViewModel>>.Success(new List<FeedItemViewModel>());
        }

        var notes = notesResponse.Data;

        // 3. 尝试获取当前用户 ID
        // 在微服务内网中，Gateway 已经把 UserID 解析并放入了 "X-User-Id" 头
        // 如果 header 不存在，说明用户未登录（因为 Gateway 允许匿名访问该路由）
        var userIdStr = Request.Headers["X-User-Id"].ToString();
        var userToken = Request.Headers["Authorization"].ToString(); // 获取 Bearer Token 用于透传

        Dictionary<string, InteractionStateDto> socialMap = new(); // 修改类型

        // 4. [聚合逻辑] 如果用户已登录，去 Social Service 查点赞状态
        if (!string.IsNullOrEmpty(userIdStr))
        {
            try
            {
                var socialClient = _clientFactory.CreateClient("social-client");

                // 构造批量查询请求
                var requestMsg = new HttpRequestMessage(HttpMethod.Post, "/api/social/status/batch");

                // [关键] 透传 Token，因为 Social Service 需要鉴权
                if (!string.IsNullOrEmpty(userToken))
                {
                    // 去掉 "Bearer " 前缀重新添加，或者直接透传
                    if (AuthenticationHeaderValue.TryParse(userToken, out var headerValue))
                    {
                        requestMsg.Headers.Authorization = headerValue;
                    }
                }
                // 同时也透传 X-User-Id，有些服务可能直接读这个
                requestMsg.Headers.Add("X-User-Id", userIdStr);

                // 提取 ID 列表
                var targetIds = notes.Select(n => n.Id.ToString()).ToList();
                requestMsg.Content = JsonContent.Create(new { TargetIds = targetIds });

                var socialResponse = await socialClient.SendAsync(requestMsg);
                if (socialResponse.IsSuccessStatusCode)
                {
                    // [修改] 反序列化为 InteractionStateDto
                    var result = await socialResponse.Content.ReadFromJsonAsync<Result<Dictionary<string, InteractionStateDto>>>();
                    if (result != null && result.IsSuccess)
                    {
                        socialMap = result.Data!;
                    }
                }
            }
            catch (Exception ex)
            {
                // [错误降级] Social 服务挂了不应该影响 Feed 流展示，只记录日志
                _logger.LogWarning(ex, "调用 Social Service 失败，降级为未点赞状态");
            }
        }

        // 5. [内存合并] 组装最终数据
        var viewModelList = notes.Select(note =>
        {
            // 尝试从 Social Map 获取状态
            var hasSocialInfo = socialMap.TryGetValue(note.Id.ToString(), out var socialInfo);

            return new FeedItemViewModel
            {
                Id = note.Id.ToString(),
                Title = note.Title,
                CoverImage = note.CoverImage,
                AuthorName = note.AuthorName,
                AuthorAvatar = note.AuthorAvatar,

                // [关键] 优先使用 Redis 的实时计数，如果没有则回退到数据库的旧值
                LikeCount = hasSocialInfo ? socialInfo.Count : note.LikeCount,

                IsLiked = hasSocialInfo && socialInfo.IsLiked
            };
        }).ToList();

        return Result<List<FeedItemViewModel>>.Success(viewModelList);
    }
}