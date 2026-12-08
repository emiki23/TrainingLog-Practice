using Microsoft.EntityFrameworkCore;
using TrainingLog.Models;

namespace TrainingLog.Data;

public sealed class WorkoutContext(DbContextOptions<WorkoutContext> options) : DbContext(options)
{
    public DbSet<Workout> Workouts => Set<Workout>();
    public DbSet<Lap> Laps => Set<Lap>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Workout>().HasIndex(x => x.FileHash).IsUnique();
        builder.Entity<Workout>().HasMany(x => x.Laps).WithOne()
            .HasForeignKey(x => x.WorkoutId).OnDelete(DeleteBehavior.Cascade);
    }
}
