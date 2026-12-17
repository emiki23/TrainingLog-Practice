namespace TrainingLog.Readers;

public sealed class WorkoutReaderFactory
{
    public const string FileFilter =
        "Тренировки (*.json, *.fit)|*.json;*.fit|Файлы JSON|*.json|Файлы Garmin FIT|*.fit";

    public IWorkoutReader Create(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".json" => new JsonReader(),
            ".fit" => new FitReader(),
            _ => throw new NotSupportedException("Формат файла не поддерживается.")
        };
}
