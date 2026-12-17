using TrainingLog.Models;

namespace TrainingLog.Services;

internal static class Analysis
{
    public const string Title = "Сравнение кругов. Средние значения по данным часов";
    public const string FilterLabel = "Средний пульс выше, уд/мин";
    public const int DefaultThreshold = 140;
    public static bool Pass(WorkoutInterval lap, double limit) => lap.HeartRate > limit;

    public static string Describe(List<WorkoutInterval> laps)
    {
        if (laps.Count == 0) return "Ручные и автоматические круги отображаются отдельно от итогов всей тренировки.";
        string Range(IEnumerable<double?> values)
        {
            var available = values.OfType<double>().ToList();
            return available.Count == 0 ? "нет данных" : $"{available.Min():0.00}…{available.Max():0.00}";
        }
        return $"Скорость: {Range(laps.Select(x => x.SpeedKmh))} км/ч     " +
            $"Пульс: {Range(laps.Select(x => x.HeartRate))} уд/мин     " +
            $"Каденс: {Range(laps.Select(x => x.Cadence))} циклов/мин";
    }
}
