namespace TrainingLog.Models;

public sealed class Workout
{
    [ColumnVisible(false)]
    public int Id { get; set; }

    [ColumnVisible(false)]
    public string FileHash { get; set; } = string.Empty;

    [ColumnTitle("Файл"), ColumnWidth(216)]
    public string FileName { get; set; } = string.Empty;

    [ColumnTitle("Вид активности"), ColumnWidth(115)]
    public string Activity { get; set; } = string.Empty;

    [ColumnTitle("Начало (местное время)"), ColumnWidth(208)]
    public string? Started { get; set; }

    [ColumnTitle("Время, с"), ColumnWidth(97)]
    public double? DurationSeconds { get; set; }

    [ColumnTitle("Дистанция, км"), ColumnWidth(110)]
    public double? DistanceKm { get; set; }

    [ColumnTitle("Шаги"), ColumnWidth(72)]
    public int? Steps { get; set; }

    [ColumnVisible(false)]
    public List<Lap> Laps { get; set; } = new();
}
