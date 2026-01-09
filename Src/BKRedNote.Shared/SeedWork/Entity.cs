using System;
using System.Collections.Generic;
using System.Text;

namespace BKRedNote.Shared.SeedWork;
public abstract class Entity
{
    public long Id { get; set; } // 使用雪花算法 ID，不用 Guid
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // 领域事件列表 (用于在 SaveChanges 时分发)
    private List<IDomainEvent> _domainEvents;
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents?.AsReadOnly();

    public void AddDomainEvent(IDomainEvent eventItem)
    {
        _domainEvents ??= new List<IDomainEvent>();
        _domainEvents.Add(eventItem);
    }

    public void ClearDomainEvents() => _domainEvents?.Clear();
}