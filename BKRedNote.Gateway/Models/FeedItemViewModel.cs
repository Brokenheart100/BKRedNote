namespace BKRedNote.Gateway.Models;

public class FeedItemViewModel
{
    public string Id { get; set; }
    public string Title { get; set; }
    public string CoverImage { get; set; }
    public string AuthorName { get; set; }
    public string AuthorAvatar { get; set; }
    public int LikeCount { get; set; }

    // [聚合字段] 当前用户是否点赞
    public bool IsLiked { get; set; }
}

// 辅助 DTO：用于反序列化 Content Service 的返回结果
// 只需要定义我们需要用到的字段
public class NoteDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string CoverImage { get; set; }
    public long AuthorId { get; set; }
    public string AuthorName { get; set; }
    public string AuthorAvatar { get; set; }
    public int LikeCount { get; set; }
}