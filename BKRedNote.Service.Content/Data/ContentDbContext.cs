using BKRedNote.Service.Content.Entities;
using Microsoft.EntityFrameworkCore;

namespace BKRedNote.Service.Content.Data;

public class ContentDbContext : DbContext
{
    public ContentDbContext(DbContextOptions<ContentDbContext> options) : base(options) { }
    public DbSet<Note> Notes { get; set; }
}