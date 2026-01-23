namespace BKRedNote.Service.Content.Contracts.DTOs;

public class NoteDto
{
    public string Id { get; set; } = string.Empty; // 对外统一用 string
    public string Title { get; set; } = string.Empty;
    public string CoverImage { get; set; } = string.Empty;
    public long AuthorId { get; set; } // 或者 string
    // ... 其他字段
    public DateTime CreatedAt { get; set; }
}