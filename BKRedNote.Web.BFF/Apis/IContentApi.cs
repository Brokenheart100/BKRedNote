using Refit;
using BKRedNote.Shared.Models;
using BKRedNote.Web.BFF.Models; // 假设 NoteDto 在这里

namespace BKRedNote.Web.BFF.Apis;

public interface IContentApi
{
    // 定义 GET 请求
    [Get("/api/note/feed")]
    Task<Result<List<NoteDto>>> GetFeedAsync(int page, int pageSize = 10);

    // 定义详情请求
    [Get("/api/note/{id}")]
    Task<Result<NoteDetailDto>> GetNoteDetailAsync(string id);
}