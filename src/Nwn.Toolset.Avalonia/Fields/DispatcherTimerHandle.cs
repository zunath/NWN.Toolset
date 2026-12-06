using Avalonia.Threading;

namespace Nwn.Toolset.Avalonia.Fields;

/// <summary>A restartable one-shot timer on the UI thread, for edits that settle after a pause.</summary>
internal sealed class DispatcherTimerHandle
{
    private readonly DispatcherTimer _timer;

    public DispatcherTimerHandle(TimeSpan delay, Action elapsed)
    {
        _timer = new DispatcherTimer { Interval = delay };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            elapsed();
        };
    }

    public void Restart()
    {
        _timer.Stop();
        _timer.Start();
    }

    public void Stop() => _timer.Stop();
}
