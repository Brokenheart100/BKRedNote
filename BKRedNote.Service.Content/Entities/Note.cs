using BKRedNote.Shared.SeedWork;

namespace BKRedNote.Service.Content.Entities;

public class Note : Entity
{
    public long AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorAvatar { get; set; } = string.Empty;

    public required string Title { get; set; }
    public string Content { get; set; } = string.Empty;

    // 封面图 (OSS 路径)
    public required string CoverImage { get; set; }

    // 图片列表 (JSON 存储)
    public List<string> ImageUrls { get; set; } = [];

    public bool IsVideo { get; set; }
    public int LikeCount { get; set; }
    public List<string> Tags { get; set; } = []; // [新增]

    // 状态: 0=草稿, 1=审核中, 2=已发布, 3=审核失败
    public int Status { get; set; } = 1;
}