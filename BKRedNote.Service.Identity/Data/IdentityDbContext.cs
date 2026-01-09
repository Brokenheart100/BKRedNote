using BKRedNote.Service.Identity.Entities;
using Microsoft.EntityFrameworkCore;

namespace BKRedNote.Service.Identity.Data;
public class IdentityDbContext : DbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // 如果有复杂的配置，建议使用 IEntityTypeConfiguration 分离配置
    }
}