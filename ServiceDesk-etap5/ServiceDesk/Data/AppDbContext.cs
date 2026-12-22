using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ServiceDesk.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<ServiceRecord> Records => Set<ServiceRecord>();
    public DbSet<RecordPhoto> RecordPhotos => Set<RecordPhoto>();
    public DbSet<ActPrint> ActPrints => Set<ActPrint>();
    public DbSet<WorkTypeTemplate> WorkTypeTemplates => Set<WorkTypeTemplate>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Обов'язково: налаштування таблиць Identity (користувачі, ролі).
        base.OnModelCreating(builder);

        builder.Entity<ServiceRecord>(e =>
        {
            // Restrict: користувача, який має записи, не можна просто видалити з бази.
            e.HasOne(r => r.CreatedBy)
                .WithMany()
                .HasForeignKey(r => r.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Assignee)
                .WithMany()
                .HasForeignKey(r => r.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(r => r.Status);
            e.HasIndex(r => r.Deadline);
        });

        // Фото та журнал друку видаляються разом із записом.
        builder.Entity<RecordPhoto>()
            .HasOne(p => p.Record)
            .WithMany(r => r.Photos)
            .HasForeignKey(p => p.RecordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ActPrint>()
            .HasOne(p => p.Record)
            .WithMany(r => r.ActPrints)
            .HasForeignKey(p => p.RecordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<WorkTypeTemplate>()
            .HasIndex(w => w.Name)
            .IsUnique();
    }
}
