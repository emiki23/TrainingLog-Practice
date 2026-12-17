namespace TrainingLog.Models;

public sealed class WorkoutData
{
    public required Workout Workout { get; init; }
    public required List<WorkoutInterval> Intervals { get; init; }
}
