namespace TrainingLog.Models;

public sealed class Workout
{
    public int Id { get; set; }

    public string FileHash { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string Activity { get; set; } = string.Empty;

    public string? Started { get; set; }

    public double? DurationSeconds { get; set; }

    public double? DistanceKm { get; set; }

    public int? Steps { get; set; }

    public List<Lap> Laps { get; set; } = new();
}
