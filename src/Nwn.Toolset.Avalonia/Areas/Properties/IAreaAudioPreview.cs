using Nwn.Authoring.Areas.Properties;

namespace Nwn.Toolset.Avalonia.Areas.Properties;

/// <summary>
/// Plays a music or ambient sound choice so a builder can hear it before picking it. A host that
/// already has a sound preview service implements this over it; without one the field shows no
/// Play button.
/// </summary>
public interface IAreaAudioPreview
{
    /// <summary>Whether sound preview works at all right now (a sound device and the game data are present).</summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Starts playing the resource that <paramref name="value"/> names for <paramref name="field"/>
    /// (a row of ambientmusic.2da or ambientsound.2da), replacing anything already playing.
    /// Returns false when that row names nothing playable.
    /// </summary>
    bool Play(AreaPropertyFieldId field, long value);

    /// <summary>Stops whatever the preview is playing.</summary>
    void Stop();
}
