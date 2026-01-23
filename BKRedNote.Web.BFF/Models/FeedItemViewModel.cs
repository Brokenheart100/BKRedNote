namespace BKRedNote.Web.BFF.Models;

// 1. [新增] 交互状态 DTO (对应 Social Service 返回的数据)
public record InteractionStateDto(bool IsLiked, int Count);

// 2. [修改] NoteDto 补全 CreatedAt
public class NoteDto
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CoverImage { get; set; } = string.Empty;
    public long AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorAvatar { get; set; } = string.Empty;
    public int LikeCount { get; set; }

    // [关键修复] 添加 CreatedAt，否则详情页会报错
    public DateTime CreatedAt { get; set; }
}

public class FeedItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CoverImage { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorAvatar { get; set; } = string.Empty;
    public int LikeCount { get; set; }
    public bool IsLiked { get; set; }
}
