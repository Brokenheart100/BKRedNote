using Wolverine.Attributes;

namespace BKRedNote.Shared.Events;

public record NoteCreatedEvent(
    long NoteId,
    string Title,
    string Content,
    string CoverImage,
    List<string> Tags,
    long AuthorId,
    string AuthorName,
    DateTime CreatedAt
);