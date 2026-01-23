namespace BKRedNote.Web.BFF.Models;

public class NoteDetailViewModel : FeedItemViewModel
{
    public string Content { get; set; } = string.Empty;
    public List<string> ImageUrls { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}

// 辅助 DTO (用于反序列化 Content Service 的详情响应)
public class NoteDetailDto : NoteDto
{
    public string Content { get; set; } = string.Empty;
    public List<string> ImageUrls { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}