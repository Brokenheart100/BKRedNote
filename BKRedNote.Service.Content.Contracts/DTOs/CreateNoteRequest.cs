namespace BKRedNote.Service.Content.Contracts.DTOs;

// 这是给 BFF 用的请求参数契约
public record CreateNoteRequest(
    string Title,
    string Content,
    string CoverImage,
    List<string> ImageUrls
);  