using Microsoft.EntityFrameworkCore;
using TrainingLog.Models;

namespace TrainingLog.Data;

public sealed class WorkoutContext(DbContextOptions<WorkoutContext> options) : DbContext(options)
{
    public DbSet<Workout> Workouts => Set<Workout>();
    public DbSet<WorkoutInterval> Laps => Set<WorkoutInterval>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Workout>().HasIndex(x => x.FileHash).IsUnique();
        builder.Entity<Workout>().HasMany(x => x.Intervals).WithOne()
            .HasForeignKey(x => x.WorkoutId).OnDelete(DeleteBehavior.Cascade);
    }
}
