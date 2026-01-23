using Wolverine.Attributes;

namespace BKRedNote.Shared.Events;

// [关键修复] 扩展事件定义，包含搜索所需的所有字段
//[MessageIdentity("note.created")]
public record NoteCreatedEvent(
    long NoteId,
    string Title,
    string Content,
    string CoverImage,
    long AuthorId,
    string AuthorName,
    DateTime CreatedAt
);