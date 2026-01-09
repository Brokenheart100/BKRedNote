using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using BKRedNote.Shared.SeedWork;

namespace BKRedNote.Service.Identity.Entities;

[Index(nameof(Mobile), IsUnique = true)] // 手机号唯一索引
public class User : Entity
{
    [MaxLength(20)]
    public required string Mobile { get; set; }

    [MaxLength(100)]
    public required string PasswordHash { get; set; } // 存储 BCrypt 哈希，绝不存明文

    [MaxLength(50)]
    public string Nickname { get; set; } = $"用户{Guid.NewGuid().ToString()[..8]}";

    [MaxLength(255)]
    public string Avatar { get; set; } = "default_avatar.png";

    [MaxLength(200)]
    public string? Bio { get; set; } // 个人简介
}