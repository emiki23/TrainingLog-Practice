using TrainingLog.Models;

namespace TrainingLog.Readers;

public interface IWorkoutReader
{
    WorkoutData Read(string fileName);
}
