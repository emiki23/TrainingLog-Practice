namespace TrainingLog.Models;

public sealed class SuuntoFile
{
    public DeviceLog? DeviceLog { get; set; }
}

public sealed class DeviceLog
{
    public Header? Header { get; set; }
    public List<WindowEntry?>? Windows { get; set; }
}

public sealed class Header
{
    public int? ActivityType { get; set; }
    public DateTimeOffset? DateTime { get; set; }
    public double? Duration { get; set; }
    public double? Distance { get; set; }
    public int? StepCount { get; set; }
}

public sealed class WindowEntry
{
    public WindowData? Window { get; set; }
    public DateTimeOffset? TimeISO8601 { get; set; }
}

public sealed class WindowData
{
    public double? Duration { get; set; }
    public double? Distance { get; set; }
    public string? Type { get; set; }
    public List<Statistic?>? Speed { get; set; }
    public List<Statistic?>? HR { get; set; }
    public List<Statistic?>? Cadence { get; set; }
}

public sealed class Statistic
{
    public double? Avg { get; set; }
}
