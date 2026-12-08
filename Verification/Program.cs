using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TrainingLog.Data;
using TrainingLog.Models;
using TrainingLog.Services;

if (args.Length != 2 || !Directory.Exists(args[0]) || Directory.Exists(args[1]))
{
    Console.Error.WriteLine("Укажите папку с тремя JSON и путь к новой папке результатов.");
    return 2;
}
Directory.CreateDirectory(args[1]);
string db = Path.Combine(args[1], "workouts.db");
var options = new DbContextOptionsBuilder<WorkoutContext>()
    .UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = db }.ToString()).Options;
var expected = new[] { ("Running_2026-10-25.json", 10), ("Walking_2026-08-24.json", 4), ("Badminton_2026-09-28.json", 0) };
using (var context = new WorkoutContext(options))
{
    context.Database.EnsureCreated();
    var store = new WorkoutService(context);
    foreach (var (file, count) in expected)
    {
        var item = WorkoutImporter.Read(Path.Combine(args[0], file));
        Check(item.Laps.Count == count, $"{file}: кругов {item.Laps.Count}");
        store.Add(item);
        Check(store.GetById(item.Id)?.Laps.Count == count, $"WorkoutService: чтение тренировки {item.Id} с кругами");
    }
}
using (var context = new WorkoutContext(options))
{
    var workouts = new Service<Workout>(context);
    var laps = new Service<Lap>(context);
    var all = workouts.GetAll();
    Check(all.Count == 3 && laps.GetAll().Count == 14, "Новый контекст: 3 тренировки и 14 кругов прочитаны из SQLite");
    var run = workouts.Get(x => x.Activity == "Бег").Single();
    Check(workouts.GetById(run.Id)?.FileName == expected[0].Item1, "Service<Workout>: поиск по типу и коду");
    var runLaps = laps.Get(x => x.WorkoutId == run.Id).OrderBy(x => x.Sequence).ToList();
    var first = runLaps.First();
    Check(first.Kind == "Ручной" && Near(first.SpeedKmh, 10.062) && Near(first.HeartRate, 115.20) && Near(first.Cadence, 78.48),
        "Первый ручной круг: 10,062 км/ч, 115,20 уд/мин, 78,48 цикл/мин");
    Check(runLaps.Count(x => x.Kind == "Ручной") == 5 && runLaps.Count(x => x.Kind == "Автоматический") == 5,
        "Бег: 5 ручных и 5 автоматических кругов");
    var high = laps.Get(x => x.WorkoutId == run.Id && Analysis.Pass(x, 140));
    Check(high.Count == 5 && high.Max(x => x.HeartRate) is double max && Math.Abs(max - 149.82) < 1e-8,
        "Predicate<Lap>: 5 кругов со средним пульсом выше 140, максимум 149,82");
    Check(laps.GetById(first.Id)?.Sequence == 1 && laps.GetById(int.MaxValue) == null, "Service<Lap>: существующий и отсутствующий коды");

    // Данные для демонстрации Add откатываются, чтобы сохранить исходные три тренировки.
    using (var transaction = context.Database.BeginTransaction())
    {
        var demonstration = new Workout { Activity = "Учебная", FileName = "demo", FileHash = Guid.NewGuid().ToString() };
        workouts.Add(demonstration);
        var added = new Lap { WorkoutId = demonstration.Id, Kind = "Ручной", Sequence = 1, Number = 1 };
        laps.Add(added);
        Check(laps.GetById(added.Id)?.WorkoutId == demonstration.Id, "Добавление объектов обоих типов одним классом Service<T>");
        transaction.Rollback();
    }
    try
    {
        workouts.Add(WorkoutImporter.Read(Path.Combine(args[0], expected[0].Item1)));
        throw new Exception("Пропущен повторный импорт");
    }
    catch (DbUpdateException)
    {
        Check(workouts.GetAll().Count == 3 && laps.GetAll().Count == 14, "Повторная запись не изменила число тренировок и кругов");
    }
    foreach (var type in new[] { typeof(Workout), typeof(Lap) })
    {
        var visible = type.GetProperties().Where(p => p.GetCustomAttribute<ColumnVisibleAttribute>()?.Value != false).ToList();
        Check(visible.Count == 6 &&
            visible.All(p => p.GetCustomAttribute<ColumnTitleAttribute>() != null && p.GetCustomAttribute<ColumnWidthAttribute>()?.Value > 0),
            $"Reflection: {type.Name}, видимых столбцов {visible.Count}, заголовки и ширина заданы");
    }
}
string fixture = Path.Combine(args[1], "fixture.json");
try
{
    File.WriteAllText(fixture, """{"DeviceLog":{"Header":{},"Windows":[{"Window":{"Type":"Lap","Speed":[{"Avg":0}],"HR":[{"Avg":null}]}}]}}""");
    var missing = WorkoutImporter.Read(fixture).Laps.Single();
    Check(missing.SpeedKmh == 0 && missing.HeartRate == null && missing.Cadence == null, "Отличаются нулевой показатель и отсутствие измерения");
    File.WriteAllText(fixture, "{");
    try { WorkoutImporter.Read(fixture); throw new Exception("Принят повреждённый JSON"); }
    catch (JsonException) { Check(true, "Повреждённый JSON распознан"); }
    File.WriteAllText(fixture, "{}");
    try { WorkoutImporter.Read(fixture); throw new Exception("Принят файл без DeviceLog.Header"); }
    catch (InvalidDataException) { Check(true, "Отсутствие заголовка тренировки распознано"); }
}
finally { File.Delete(fixture); }
Console.WriteLine("Все проверки пройдены.");
return 0;

static bool Near(double? value, double expected) => value.HasValue && Math.Abs(value.Value - expected) < 1e-8;

static void Check(bool success, string text)
{
    if (!success) throw new InvalidOperationException(text);
    Console.WriteLine("[OK] " + text);
}
