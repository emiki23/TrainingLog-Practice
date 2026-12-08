using Microsoft.EntityFrameworkCore;
using TrainingLog.Data;
using TrainingLog.Models;

namespace TrainingLog.Services;

public sealed class WorkoutService(WorkoutContext context)
{
    public List<Workout> GetAll() => context.Workouts.AsNoTracking().OrderBy(x => x.Id).ToList();

    public Workout? GetById(int id) => context.Workouts.AsNoTracking()
        .Include(x => x.Laps).SingleOrDefault(x => x.Id == id);

    public void Add(Workout workout)
    {
        try
        {
            context.Workouts.Add(workout);
            context.SaveChanges();
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }
}
