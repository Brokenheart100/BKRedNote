namespace BKRedNote.Service.Content.Features.Notes;

// 1. Command (前端传来的请求)
public record CreateNoteCommand(
    string Title,
    string Content,
    string CoverImage,
    List<string> ImageUrls,
        List<string> Tags
);

public record CreateNoteRequest(
    string Title,
    string Content,
    string CoverImage,
    List<string> ImageUrls,
    List<string> Tags // [新增]
);

// 2. Event (我们要发送给 MQ 的事件)
//public record NoteCreatedEvent(long NoteId, string Title);

// 3. Response (返回给前端的结果)
public record NoteCreatedResponse(long NoteId);