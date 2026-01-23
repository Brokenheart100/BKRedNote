using BKRedNote.Shared.Models;
using BKRedNote.Web.BFF.Models;
using Refit;
// 假设 NoteIndex 定义在 Shared 或者 BFF 也有副本
// 这里为了演示，我们直接用 dynamic 或者新建一个 SearchResultDto
// 建议在 BFF Models 里新建 SearchNoteDto 对应 Search Service 的 NoteIndex

namespace BKRedNote.Web.BFF.Apis;

public interface ISearchApi
{
    [Get("/api/search/notes")]
    Task<Result<List<NoteDto>>> SearchNotesAsync(string q);
}