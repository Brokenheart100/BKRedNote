using BKRedNote.Service.Social.Entities;
using Microsoft.EntityFrameworkCore;

namespace BKRedNote.Service.Social.Data;

public class SocialDbContext : DbContext
{
    public SocialDbContext(DbContextOptions<SocialDbContext> options) : base(options) { }
    public DbSet<UserInteraction> Interactions { get; set; }
}