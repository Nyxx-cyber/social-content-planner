using ContentPlanner.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ContentPlanner.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostComment> PostComments => Set<PostComment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Client>(e =>
        {
            e.HasIndex(c => c.ReviewToken).IsUnique();
            e.HasIndex(c => c.Name);
            e.Property(c => c.Colour).HasMaxLength(7);
        });

        b.Entity<Post>(e =>
        {
            // Store enums as readable text, not numbers, so the database makes sense on its own.
            e.Property(p => p.Platform).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(p => new { p.ClientId, p.ScheduledFor });
            e.HasIndex(p => p.Status);
            e.HasOne(p => p.Client).WithMany(c => c.Posts).HasForeignKey(p => p.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(p => p.FullText);
        });

        b.Entity<PostComment>(e =>
        {
            e.Property(c => c.Author).HasConversion<string>().HasMaxLength(10);
            e.HasOne(c => c.Post).WithMany(p => p.Comments).HasForeignKey(c => c.PostId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
