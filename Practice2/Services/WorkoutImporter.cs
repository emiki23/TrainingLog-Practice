using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using TrainingLog.Models;

namespace TrainingLog.Services;

public static class WorkoutImporter
{
    public static Workout Read(string path)
    {
        using var stream = File.OpenRead(path);
        string hash = Convert.ToHexString(SHA256.HashData(stream));
        stream.Position = 0;
        var log = JsonSerializer.Deserialize<SuuntoFile>(stream)?.DeviceLog;
        if (log?.Header is not { } header)
            throw new InvalidDataException("В документе отсутствует раздел DeviceLog.Header.");
        var workout = new Workout
        {
            FileName = Path.GetFileName(path),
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
        ReadLaps(log, workout);
        return workout;
    }

    private static void ReadLaps(DeviceLog log, Workout workout)
    {
        int manual = 0, automatic = 0;
        foreach (var record in log.Windows ?? [])
        {
            if (record?.Window is not { Type: "Lap" or "Autolap" } window) continue;
            bool auto = window.Type == "Autolap";
            var lap = new Lap
            {
                Sequence = workout.Laps.Count + 1,
                Kind = auto ? "Автоматический" : "Ручной",
                Number = auto ? ++automatic : ++manual,
                EndTime = record.TimeISO8601?.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                SpeedKmh = Average(window.Speed) * 3.6,
                HeartRate = Average(window.HR) * 60,
                Cadence = Average(window.Cadence) * 60
            };
            workout.Laps.Add(lap);
        }
    }

    private static double? Average(List<Statistic?>? values) =>
        values?.Select(x => x?.Avg).FirstOrDefault(x => x.HasValue);
}
