using Nwn.Authoring.Areas.Properties;
using Nwn.Toolset.Avalonia.Areas.Properties;

namespace Nwn.Toolset.Avalonia.Tests.Support;

internal sealed class FakeAudioPreview : IAreaAudioPreview
{
    public List<string> Calls { get; } = new();

    public bool IsAvailable => true;

    public bool Play(AreaPropertyFieldId field, long value)
    {
        Calls.Add($"play {field} {value}");
        return true;
    }

    public void Stop() => Calls.Add("stop");
}
