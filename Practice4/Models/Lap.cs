namespace TrainingLog.Models;

public sealed class Lap
{
    [ColumnVisible(false)]
    public int Id { get; set; }

    [ColumnVisible(false)]
    public int WorkoutId { get; set; }

    [ColumnVisible(false)]
    public int Sequence { get; set; }

    [ColumnTitle("Тип круга"), ColumnWidth(145)]
    public string Kind { get; set; } = string.Empty;

    [ColumnTitle("№ в группе"), ColumnWidth(95)]
    public int Number { get; set; }

    [ColumnTitle("Окончание"), ColumnWidth(102)]
    public string? EndTime { get; set; }

    [ColumnTitle("Скорость, км/ч"), ColumnWidth(142)]
    public double? SpeedKmh { get; set; }

    [ColumnTitle("Пульс, уд/мин"), ColumnWidth(142)]
    public double? HeartRate { get; set; }

    [ColumnTitle("Каденс, цикл/мин"), ColumnWidth(150)]
    public double? Cadence { get; set; }
}
