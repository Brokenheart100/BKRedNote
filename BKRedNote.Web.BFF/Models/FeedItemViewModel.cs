namespace BKRedNote.Web.BFF.Models;

// 最终返回给前端的数据
public class FeedItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CoverImage { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorAvatar { get; set; } = string.Empty;
    public int LikeCount { get; set; }

    // [聚合字段] 当前用户是否点赞
    public bool IsLiked { get; set; }
}

// 辅助 DTO：用于反序列化 Content Service 的返回结果
public class NoteDto
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CoverImage { get; set; } = string.Empty;
    public long AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorAvatar { get; set; } = string.Empty;
    public int LikeCount { get; set; }
}