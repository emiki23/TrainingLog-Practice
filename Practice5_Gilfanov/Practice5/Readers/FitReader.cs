using System.Globalization;
using System.Security.Cryptography;
using Dynastream.Fit;
using TrainingLog.Models;

namespace TrainingLog.Readers;

public sealed class FitReader : IWorkoutReader
{
    public WorkoutData Read(string fileName)
    {
        using var stream = System.IO.File.OpenRead(fileName);
        var data = ReadFitData(stream);
        if (data.Sessions.Count == 0)
            throw new InvalidDataException("В FIT-файле отсутствует информация о тренировке.");
        if (data.Sessions.Count > 1)
            throw new InvalidDataException("Выберите FIT-файл с одной спортивной сессией.");

        var session = data.Sessions[0];
        var sport = session.GetSport();
        var profile = session.GetSportProfileNameAsString();
        stream.Position = 0;
        var workout = new Workout
        {
            FileName = Path.GetFileName(fileName),
            FileHash = Convert.ToHexString(SHA256.HashData(stream)),
            Activity = sport switch
            {
                Sport.Running => "Бег",
                Sport.Walking => "Ходьба",
                Sport.Racket when string.Equals(profile, "Badminton", StringComparison.OrdinalIgnoreCase) => "Бадминтон",
                _ => string.IsNullOrWhiteSpace(profile) ? sport?.ToString() ?? "Не указан" : profile
            },
            Started = FormatTime(session.GetStartTime(), data.UtcOffset, "dd.MM.yyyy HH:mm:ss zzz"),
            DistanceKm = session.GetTotalDistance() / 1000d,
            DurationSeconds = session.GetTotalElapsedTime() ?? session.GetTotalTimerTime(),
            Steps = sport is Sport.Running or Sport.Walking && session.GetTotalStrides() is uint cycles
                ? checked((int)cycles * 2) : null
        };

        var intervals = new List<WorkoutInterval>();
        var counts = new Dictionary<string, int>();
        foreach (var lap in data.Laps)
        {
            string kind = lap.GetLapTrigger() switch
            {
                LapTrigger.Manual => "Ручной",
                LapTrigger.SessionEnd => "Завершение",
                null or LapTrigger.Invalid => "Круг",
                _ => "Автоматический"
            };
            counts[kind] = counts.GetValueOrDefault(kind) + 1;
            intervals.Add(new WorkoutInterval
            {
                Sequence = intervals.Count + 1,
                Kind = kind,
                Number = counts[kind],
                StartTime = FormatTime(lap.GetStartTime(), data.UtcOffset, "HH:mm:ss"),
                EndTime = FormatTime(lap.GetTimestamp(), data.UtcOffset, "HH:mm:ss"),
                Distance = lap.GetTotalDistance(),
                Duration = lap.GetTotalElapsedTime() ?? lap.GetTotalTimerTime(),
                SpeedKmh = (lap.GetEnhancedAvgSpeed() ?? lap.GetAvgSpeed()) * 3.6,
                HeartRate = lap.GetAvgHeartRate(),
                Cadence = lap.GetAvgCadence() + (lap.GetAvgFractionalCadence() ?? 0d)
            });
        }
        return new WorkoutData { Workout = workout, Intervals = intervals };
    }

    private static string? FormatTime(Dynastream.Fit.DateTime? time, TimeSpan offset, string format)
    {
        if (time == null) return null;
        return new DateTimeOffset(time.GetDateTime(), TimeSpan.Zero)
            .ToOffset(offset).ToString(format, CultureInfo.InvariantCulture);
    }

    private static FitData ReadFitData(Stream stream)
    {
        var data = new FitData();
        var decode = new Decode();
        var broadcaster = new MesgBroadcaster();
        decode.MesgEvent += broadcaster.OnMesg;
        decode.MesgDefinitionEvent += broadcaster.OnMesgDefinition;
        broadcaster.RecordMesgEvent += data.OnRecordMesg;
        broadcaster.SessionMesgEvent += data.OnSessionMesg;
        broadcaster.LapMesgEvent += data.OnLapMesg;
        broadcaster.ActivityMesgEvent += data.OnActivityMesg;

        if (stream.Length < 14 || !decode.CheckIntegrity(stream))
            throw new InvalidDataException("Повреждён FIT-файл. Проверьте его размер и контрольную сумму.");
        stream.Position = 0;
        if (!decode.Read(stream))
            throw new InvalidDataException("Не удалось прочитать данные FIT.");
        return data;
    }
}
