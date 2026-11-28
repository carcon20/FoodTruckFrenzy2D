// Anything that can show a progress circle.
public interface StationProgress
{
    bool IsBusy { get; }
    float Progress { get; }   // 0 = just started, 1 = done
}