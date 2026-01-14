using BKRedNote.Shared.SeedWork;
using Microsoft.EntityFrameworkCore;

namespace BKRedNote.Service.Social.Entities;

// 联合主键 (UserId, TargetId, Type) 防止重复点赞
[PrimaryKey(nameof(UserId), nameof(TargetId), nameof(Type))]
public class UserInteraction
{
    public long UserId { get; set; } // 操作人
    public long TargetId { get; set; } // 目标ID (笔记ID 或 用户ID)

    // 0=点赞笔记, 1=收藏笔记, 2=关注用户
    public int Type { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}