using BKRedNote.Service.Search.Models;
using Meilisearch;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace BKRedNote.Service.Search.Features.Search;

public static class SearchEndpoint
{
    [WolverineGet("/api/search/notes")]
    public static async Task<BKRedNote.Shared.Models.Result<List<NoteIndex>>> Handle(
        [FromQuery] string q,
        MeilisearchClient client,
        ILogger<NoteIndex> logger)
    {
        // 1. 空参数检查
        if (string.IsNullOrWhiteSpace(q))
            return BKRedNote.Shared.Models.Result<List<NoteIndex>>.Success(new List<NoteIndex>());

        // ▼▼▼ [核心修复] 必须包裹 try-catch ▼▼▼
        try
        {
            var index = client.Index("notes");

            var result = await index.SearchAsync<NoteIndex>(q, new SearchQuery
            {
                Limit = 20,
                AttributesToHighlight = new[] { "title", "content" },
                HighlightPreTag = "<em>",
                HighlightPostTag = "</em>"
            });

            return BKRedNote.Shared.Models.Result<List<NoteIndex>>.Success(result.Hits.ToList());
        }
        catch (Exception ex)
        {
            // 2. 详细记录错误原因
            logger.LogError(ex, "Meilisearch 查询发生异常。查询词: {Query}", q);

            // 3. [降级处理] 发生任何错误（连不上、没索引）都返回空列表，不要崩 500
            // 这样前端只会显示“未找到笔记”，而不会红屏报错
            return BKRedNote.Shared.Models.Result<List<NoteIndex>>.Success(new List<NoteIndex>());
        }
        // ▲▲▲ 修复结束 ▲▲▲
    }
}