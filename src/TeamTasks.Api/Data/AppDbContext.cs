using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Models;

namespace TeamTasks.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<TaskItem> Tasks => Set<TaskItem>();
        public DbSet<SubTask> SubTasks => Set<SubTask>();
        public DbSet<StatusChange> StatusChanges => Set<StatusChange>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
        {
            // Enum'ları metine çeviriyor
            configuration.Properties<UserRole>().HaveConversion<string>();
            configuration.Properties<TaskPriority>().HaveConversion<string>();
            configuration.Properties<TaskItemStatus>().HaveConversion<string>();

            configuration.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasData(
                new User { Id = 1, Name = "Ayşe", Role = UserRole.Manager },
                new User { Id = 2, Name = "Mehmet", Role = UserRole.Member },
                new User { Id = 3, Name = "Zeynep", Role = UserRole.Member },
                new User { Id = 4, Name = "Can", Role = UserRole.Member });

            // These indexes contain every column the workload report reads from the two tables.
            modelBuilder.Entity<TaskItem>()
                .HasIndex(task => new { task.AssigneeId, task.Status, task.DueDate });

            modelBuilder.Entity<StatusChange>()
                .HasIndex(change => new { change.TaskItemId, change.ToStatus, change.ChangedAt });

            // Task'i olan kullanıcı silinemez
            modelBuilder.Entity<TaskItem>()
                .HasOne(task => task.Assignee)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StatusChange>()
                .HasOne(change => change.ChangedBy)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
