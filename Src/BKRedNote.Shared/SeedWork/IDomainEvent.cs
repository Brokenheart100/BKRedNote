using System;
using System.Collections.Generic;
using System.Text;

namespace BKRedNote.Shared.SeedWork;
/// <summary>
/// 领域事件标记接口
/// 所有领域事件（如 NoteCreatedEvent）都必须实现此接口
/// </summary>
public interface IDomainEvent
{
    // 目前这是一个空的标记接口
    // 后续如果引入 MediatR，可以让它继承 INotification
}
