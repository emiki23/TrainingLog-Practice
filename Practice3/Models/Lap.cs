namespace TrainingLog.Models;

public sealed class Lap
{
    public int Id { get; set; }

    public int WorkoutId { get; set; }

    public int Sequence { get; set; }

    public string Kind { get; set; } = string.Empty;

    public int Number { get; set; }

    public string? EndTime { get; set; }

    public double? SpeedKmh { get; set; }

    public double? HeartRate { get; set; }

    public double? Cadence { get; set; }
}
