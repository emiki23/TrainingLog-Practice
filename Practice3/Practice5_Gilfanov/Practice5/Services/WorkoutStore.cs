using Microsoft.EntityFrameworkCore;
using TrainingLog.Data;
using TrainingLog.Models;

namespace TrainingLog.Services;

public sealed class WorkoutStore(WorkoutContext context, Service<Workout> workouts,
    Service<WorkoutInterval> intervals)
{
    public (int Id, bool IsNew) Save(WorkoutData data)
    {
        // Одна транзакция на тренировку. Ошибка в любом круге отменяет всю запись.
        using var transaction = context.Database.BeginTransaction();
        try
        {
            var existing = context.Workouts.Include(x => x.Intervals)
                .SingleOrDefault(x => x.FileHash == data.Workout.FileHash);
            if (existing != null)
            {
                // Повторное открытие исходного файла дополняет старые записи из практики 4.
                var bySequence = data.Intervals.ToDictionary(x => x.Sequence);
                foreach (var lap in existing.Intervals)
                {
                    if (!bySequence.TryGetValue(lap.Sequence, out var source)) continue;
                    lap.StartTime ??= source.StartTime;
                    lap.Duration ??= source.Duration;
                    lap.Distance ??= source.Distance;
                }
                context.SaveChanges();
                transaction.Commit();
                return (existing.Id, false);
            }

            workouts.Add(data.Workout);
            foreach (var lap in data.Intervals)
                lap.WorkoutId = data.Workout.Id;
            intervals.AddRange(data.Intervals);
            transaction.Commit();
            return (data.Workout.Id, true);
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }
}
