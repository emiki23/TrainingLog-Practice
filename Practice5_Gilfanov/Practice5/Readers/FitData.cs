using Dynastream.Fit;

namespace TrainingLog.Readers;

// Garmin SDK отправляет сообщения разных типов по мере чтения файла.
public sealed class FitData
{
    public List<RecordMesg> Records { get; } = new();
    public List<SessionMesg> Sessions { get; } = new();
    public List<LapMesg> Laps { get; } = new();
    public TimeSpan UtcOffset { get; private set; }

    public void OnRecordMesg(object sender, MesgEventArgs e) => Records.Add((RecordMesg)e.mesg);
    public void OnSessionMesg(object sender, MesgEventArgs e) => Sessions.Add((SessionMesg)e.mesg);
    public void OnLapMesg(object sender, MesgEventArgs e) => Laps.Add((LapMesg)e.mesg);

    public void OnActivityMesg(object sender, MesgEventArgs e)
    {
        var activity = (ActivityMesg)e.mesg;
        if (activity.GetLocalTimestamp() is uint local && activity.GetTimestamp() is { } utc)
        {
            long seconds = (long)local - utc.GetTimeStamp();
            if (Math.Abs(seconds) <= 14 * 3600 && seconds % 60 == 0)
                UtcOffset = TimeSpan.FromSeconds(seconds);
        }
    }
}
