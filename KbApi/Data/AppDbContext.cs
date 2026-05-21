using Microsoft.EntityFrameworkCore;
using KbApi.Models;

namespace KbApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Document> Documents { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Document>()
            .HasIndex(d => d.Path);
    }
}
