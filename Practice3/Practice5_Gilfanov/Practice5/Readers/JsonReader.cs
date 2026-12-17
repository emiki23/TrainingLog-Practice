using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using TrainingLog.Models;

namespace TrainingLog.Readers;

public sealed class JsonReader : IWorkoutReader
{
    public WorkoutData Read(string fileName)
    {
        using var stream = File.OpenRead(fileName);
        string hash = Convert.ToHexString(SHA256.HashData(stream));
        stream.Position = 0;
        var log = JsonSerializer.Deserialize<SuuntoFile>(stream)?.DeviceLog;
        if (log?.Header is not { } header)
            throw new InvalidDataException("В документе отсутствует раздел DeviceLog.Header.");
        if (header.ActivityType == null && header.DateTime == null && header.Duration == null && header.Distance == null)
            throw new InvalidDataException("В заголовке JSON отсутствуют сведения о тренировке.");

        var workout = new Workout
        {
            FileName = Path.GetFileName(fileName),
            FileHash = hash,
            Activity = header.ActivityType switch
            {
                3 => "Бег",
                12 => "Ходьба",
                34 => "Бадминтон",
                null => "Не указан",
                var n => $"Вид {n}"
            },
            Started = header.DateTime?.ToString("dd.MM.yyyy HH:mm:ss zzz", CultureInfo.InvariantCulture),
            DurationSeconds = header.Duration,
            DistanceKm = header.Distance / 1000,
            Steps = header.StepCount
        };
        return new WorkoutData { Workout = workout, Intervals = ReadIntervals(log) };
    }

    private static List<WorkoutInterval> ReadIntervals(DeviceLog log)
    {
        var intervals = new List<WorkoutInterval>();
        int manual = 0, automatic = 0;
        foreach (var record in log.Windows ?? [])
        {
            if (record?.Window is not { Type: "Lap" or "Autolap" } window) continue;
            bool auto = window.Type == "Autolap";
            var lap = new WorkoutInterval
            {
                Sequence = intervals.Count + 1,
                Kind = auto ? "Автоматический" : "Ручной",
                Number = auto ? ++automatic : ++manual,
                StartTime = window.Duration is double seconds
                    ? record.TimeISO8601?.AddSeconds(-seconds).ToString("HH:mm:ss", CultureInfo.InvariantCulture)
                    : null,
                Distance = window.Distance,
                Duration = window.Duration,
                EndTime = record.TimeISO8601?.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                SpeedKmh = Average(window.Speed) * 3.6,
                HeartRate = Average(window.HR) * 60,
                Cadence = Average(window.Cadence) * 60
            };
            intervals.Add(lap);
        }
        return intervals;
    }

    private static double? Average(List<Statistic?>? values) =>
        values?.Select(x => x?.Avg).FirstOrDefault(x => x.HasValue);
}
