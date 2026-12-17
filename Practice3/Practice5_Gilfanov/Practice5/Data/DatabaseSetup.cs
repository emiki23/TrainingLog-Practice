using Microsoft.EntityFrameworkCore;

namespace TrainingLog.Data;

public static class DatabaseSetup
{
    public static void Initialize(WorkoutContext context)
    {
        context.Database.EnsureCreated();

        // У пользователей четвёртой практики таблица Laps уже содержит записи.
        using var transaction = context.Database.BeginTransaction();
        var columns = context.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('Laps')")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!columns.Contains("StartTime"))
            context.Database.ExecuteSqlRaw("ALTER TABLE Laps ADD COLUMN StartTime TEXT NULL");
        if (!columns.Contains("Distance"))
            context.Database.ExecuteSqlRaw("ALTER TABLE Laps ADD COLUMN Distance REAL NULL");
        if (!columns.Contains("Duration"))
            context.Database.ExecuteSqlRaw("ALTER TABLE Laps ADD COLUMN Duration REAL NULL");
        transaction.Commit();
    }
}
