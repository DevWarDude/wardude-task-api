using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WarDudeTaskApi.Models;

namespace WarDudeTaskApi.Data;

public class TaskDbContext : IdentityDbContext<IdentityUser>
{
    public TaskDbContext(DbContextOptions<TaskDbContext> options)
        : base(options)
    {
    }

    public DbSet<TaskItem> Task => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var task = modelBuilder.Entity<TaskItem>();

        // Task ownership
        task.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Database validation
        task.ToTable("Task", table =>
        {
            table.HasCheckConstraint(
                "CK_Task_Title",
                """
            "Title" ~ '[^[:space:]]'
            AND char_length("Title") <= 100
            """
            );

            table.HasCheckConstraint(
                "CK_Task_Description",
                """
            char_length("Description") <= 1000
            """
            );
        });

        // Composite index
        task.HasIndex(t => new
        {
            t.UserId,
            t.CreatedAt,
            t.Id
        })
        .IsDescending(false, true, false);
    }
}
