namespace BKRedNote.Service.Search.Models;

public class NoteIndex
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    // 内容可能很长，如果不做全文高亮，可以截取
    public string Content { get; set; } = string.Empty;

    public string CoverImage { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;

    // 用于排序
    public long CreatedAtUnix { get; set; }
    public int LikeCount { get; set; }
}