using System.Globalization;
using System.Text.Json;
using Nwn.Authoring.Areas.Properties;

namespace Nwn.Toolset.Avalonia.Areas.Properties;

/// <summary>Complete host-replaceable text for the shared area Properties page.</summary>
public sealed class AreaPropertiesTexts
{
    private const string ResourceName = "Nwn.Toolset.Avalonia.Localization.AreaPropertiesEnglish.json";
    private readonly IReadOnlyDictionary<AreaPropertiesStringId, string> _values;

    public static AreaPropertiesTexts English { get; } = LoadEnglish();

    public AreaPropertiesTexts(IReadOnlyDictionary<AreaPropertiesStringId, string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var ids = Enum.GetValues<AreaPropertiesStringId>();
        if (values.Count != ids.Length || ids.Any(id => !values.ContainsKey(id)))
            throw new ArgumentException("The area Properties catalog does not match its typed IDs.", nameof(values));

        _values = new Dictionary<AreaPropertiesStringId, string>(values);
    }

    public string Get(AreaPropertiesStringId id, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, _values[id], args);

    /// <summary>The caption of one native area property group.</summary>
    public string GroupTitle(AreaPropertyGroupId id) => Get(id switch
    {
        AreaPropertyGroupId.Identity => AreaPropertiesStringId.GroupIdentity,
        AreaPropertyGroupId.Flags => AreaPropertiesStringId.GroupFlags,
        AreaPropertyGroupId.Lighting => AreaPropertiesStringId.GroupLighting,
        AreaPropertyGroupId.Weather => AreaPropertiesStringId.GroupWeather,
        AreaPropertyGroupId.Loading => AreaPropertiesStringId.GroupLoading,
        AreaPropertyGroupId.Audio => AreaPropertiesStringId.GroupAudio,
        AreaPropertyGroupId.Scripts => AreaPropertiesStringId.GroupScripts,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
    });

    /// <summary>The label of one native area property.</summary>
    public string FieldLabel(AreaPropertyFieldId id) => Get(id switch
    {
        AreaPropertyFieldId.Name => AreaPropertiesStringId.FieldName,
        AreaPropertyFieldId.Tag => AreaPropertiesStringId.FieldTag,
        AreaPropertyFieldId.ResRef => AreaPropertiesStringId.FieldResRef,
        AreaPropertyFieldId.Tileset => AreaPropertiesStringId.FieldTileset,
        AreaPropertyFieldId.Width => AreaPropertiesStringId.FieldWidth,
        AreaPropertyFieldId.Height => AreaPropertiesStringId.FieldHeight,
        AreaPropertyFieldId.Comments => AreaPropertiesStringId.FieldComments,
        AreaPropertyFieldId.Flags => AreaPropertiesStringId.FieldFlags,
        AreaPropertyFieldId.NoRest => AreaPropertiesStringId.FieldNoRest,
        AreaPropertyFieldId.PlayerVsPlayer => AreaPropertiesStringId.FieldPlayerVsPlayer,
        AreaPropertyFieldId.LightingScheme => AreaPropertiesStringId.FieldLightingScheme,
        AreaPropertyFieldId.SkyBox => AreaPropertiesStringId.FieldSkyBox,
        AreaPropertyFieldId.DayNightCycle => AreaPropertiesStringId.FieldDayNightCycle,
        AreaPropertyFieldId.IsNight => AreaPropertiesStringId.FieldIsNight,
        AreaPropertyFieldId.SunAmbientColor => AreaPropertiesStringId.FieldSunAmbientColor,
        AreaPropertyFieldId.SunDiffuseColor => AreaPropertiesStringId.FieldSunDiffuseColor,
        AreaPropertyFieldId.SunShadows => AreaPropertiesStringId.FieldSunShadows,
        AreaPropertyFieldId.SunFogAmount => AreaPropertiesStringId.FieldSunFogAmount,
        AreaPropertyFieldId.MoonAmbientColor => AreaPropertiesStringId.FieldMoonAmbientColor,
        AreaPropertyFieldId.MoonDiffuseColor => AreaPropertiesStringId.FieldMoonDiffuseColor,
        AreaPropertyFieldId.MoonShadows => AreaPropertiesStringId.FieldMoonShadows,
        AreaPropertyFieldId.MoonFogAmount => AreaPropertiesStringId.FieldMoonFogAmount,
        AreaPropertyFieldId.FogClipDist => AreaPropertiesStringId.FieldFogClipDist,
        AreaPropertyFieldId.ChanceRain => AreaPropertiesStringId.FieldChanceRain,
        AreaPropertyFieldId.ChanceSnow => AreaPropertiesStringId.FieldChanceSnow,
        AreaPropertyFieldId.ChanceLightning => AreaPropertiesStringId.FieldChanceLightning,
        AreaPropertyFieldId.WindPower => AreaPropertiesStringId.FieldWindPower,
        AreaPropertyFieldId.LoadScreenID => AreaPropertiesStringId.FieldLoadScreen,
        AreaPropertyFieldId.Interior => AreaPropertiesStringId.FieldInterior,
        AreaPropertyFieldId.Underground => AreaPropertiesStringId.FieldUnderground,
        AreaPropertyFieldId.Natural => AreaPropertiesStringId.FieldNatural,
        AreaPropertyFieldId.SunFogColor => AreaPropertiesStringId.FieldSunFogColor,
        AreaPropertyFieldId.MoonFogColor => AreaPropertiesStringId.FieldMoonFogColor,
        AreaPropertyFieldId.ShadowOpacity => AreaPropertiesStringId.FieldShadowOpacity,
        AreaPropertyFieldId.ModSpotCheck => AreaPropertiesStringId.FieldModSpotCheck,
        AreaPropertyFieldId.ModListenCheck => AreaPropertiesStringId.FieldModListenCheck,
        AreaPropertyFieldId.OnEnter => AreaPropertiesStringId.FieldOnEnter,
        AreaPropertyFieldId.OnExit => AreaPropertiesStringId.FieldOnExit,
        AreaPropertyFieldId.OnHeartbeat => AreaPropertiesStringId.FieldOnHeartbeat,
        AreaPropertyFieldId.OnUserDefined => AreaPropertiesStringId.FieldOnUserDefined,
        AreaPropertyFieldId.MusicDay => AreaPropertiesStringId.FieldMusicDay,
        AreaPropertyFieldId.MusicNight => AreaPropertiesStringId.FieldMusicNight,
        AreaPropertyFieldId.MusicBattle => AreaPropertiesStringId.FieldMusicBattle,
        AreaPropertyFieldId.MusicDelay => AreaPropertiesStringId.FieldMusicDelay,
        AreaPropertyFieldId.AmbientSndDay => AreaPropertiesStringId.FieldAmbientSndDay,
        AreaPropertyFieldId.AmbientSndNight => AreaPropertiesStringId.FieldAmbientSndNight,
        AreaPropertyFieldId.AmbientSndDayVol => AreaPropertiesStringId.FieldAmbientSndDayVol,
        AreaPropertyFieldId.AmbientSndNitVol => AreaPropertiesStringId.FieldAmbientSndNitVol,
        AreaPropertyFieldId.EnvAudio => AreaPropertiesStringId.FieldEnvAudio,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
    });

    /// <summary>The help line under one native area property, or null.</summary>
    public string? FieldDescription(AreaPropertyFieldId id) => id switch
    {
        AreaPropertyFieldId.ResRef => Get(AreaPropertiesStringId.ResRefDescription),
        AreaPropertyFieldId.Flags => Get(AreaPropertiesStringId.FlagsDescription),
        AreaPropertyFieldId.Interior => Get(AreaPropertiesStringId.DescriptionInterior),
        AreaPropertyFieldId.Underground => Get(AreaPropertiesStringId.DescriptionUnderground),
        AreaPropertyFieldId.Natural => Get(AreaPropertiesStringId.DescriptionNatural),
        AreaPropertyFieldId.SunFogColor => Get(AreaPropertiesStringId.DescriptionSunFogColor),
        AreaPropertyFieldId.MoonFogColor => Get(AreaPropertiesStringId.DescriptionMoonFogColor),
        AreaPropertyFieldId.ShadowOpacity => Get(AreaPropertiesStringId.DescriptionShadowOpacity),
        AreaPropertyFieldId.ModSpotCheck => Get(AreaPropertiesStringId.DescriptionModSpotCheck),
        AreaPropertyFieldId.ModListenCheck => Get(AreaPropertiesStringId.DescriptionModListenCheck),
        AreaPropertyFieldId.OnEnter => Get(AreaPropertiesStringId.DescriptionOnEnter),
        AreaPropertyFieldId.OnExit => Get(AreaPropertiesStringId.DescriptionOnExit),
        AreaPropertyFieldId.OnHeartbeat => Get(AreaPropertiesStringId.DescriptionOnHeartbeat),
        AreaPropertyFieldId.OnUserDefined => Get(AreaPropertiesStringId.DescriptionOnUserDefined),
        AreaPropertyFieldId.MusicDay => Get(AreaPropertiesStringId.DescriptionMusicDay),
        AreaPropertyFieldId.MusicNight => Get(AreaPropertiesStringId.DescriptionMusicNight),
        AreaPropertyFieldId.MusicBattle => Get(AreaPropertiesStringId.DescriptionMusicBattle),
        AreaPropertyFieldId.MusicDelay => Get(AreaPropertiesStringId.DescriptionMusicDelay),
        AreaPropertyFieldId.AmbientSndDay => Get(AreaPropertiesStringId.DescriptionAmbientSndDay),
        AreaPropertyFieldId.AmbientSndNight => Get(AreaPropertiesStringId.DescriptionAmbientSndNight),
        AreaPropertyFieldId.AmbientSndDayVol => Get(AreaPropertiesStringId.DescriptionAmbientSndDayVol),
        AreaPropertyFieldId.AmbientSndNitVol => Get(AreaPropertiesStringId.DescriptionAmbientSndNitVol),
        AreaPropertyFieldId.EnvAudio => Get(AreaPropertiesStringId.DescriptionEnvAudio),
        AreaPropertyFieldId.PlayerVsPlayer => Get(AreaPropertiesStringId.DescriptionPlayerVsPlayer),
        AreaPropertyFieldId.SunFogAmount => Get(AreaPropertiesStringId.DescriptionSunFogAmount),
        AreaPropertyFieldId.MoonFogAmount => Get(AreaPropertiesStringId.DescriptionMoonFogAmount),
        AreaPropertyFieldId.ChanceRain => Get(AreaPropertiesStringId.DescriptionChanceRain),
        AreaPropertyFieldId.ChanceSnow => Get(AreaPropertiesStringId.DescriptionChanceSnow),
        AreaPropertyFieldId.ChanceLightning => Get(AreaPropertiesStringId.DescriptionChanceLightning),
        AreaPropertyFieldId.WindPower => Get(AreaPropertiesStringId.DescriptionWindPower),
        _ => null,
    };

    /// <summary>The caption of the "bit clear" option of a bit toggle, or null when the field is not one.</summary>
    public string? ToggleOffLabel(AreaPropertyFieldId id) => id switch
    {
        AreaPropertyFieldId.Interior => Get(AreaPropertiesStringId.ToggleExterior),
        AreaPropertyFieldId.Underground => Get(AreaPropertiesStringId.ToggleAboveGround),
        AreaPropertyFieldId.Natural => Get(AreaPropertiesStringId.ToggleArtificial),
        _ => null,
    };

    /// <summary>The caption of the "bit set" option of a bit toggle, or null when the field is not one.</summary>
    public string? ToggleOnLabel(AreaPropertyFieldId id) => id switch
    {
        AreaPropertyFieldId.Interior => Get(AreaPropertiesStringId.ToggleInterior),
        AreaPropertyFieldId.Underground => Get(AreaPropertiesStringId.ToggleUnderground),
        AreaPropertyFieldId.Natural => Get(AreaPropertiesStringId.ToggleNatural),
        _ => null,
    };

    /// <summary>The caption of one stored value of a fixed-choice field.</summary>
    public string FixedChoiceLabel(AreaPropertyFieldId id, long value) => Get((id, value) switch
    {
        (AreaPropertyFieldId.PlayerVsPlayer, 0) or (AreaPropertyFieldId.WindPower, 0) => AreaPropertiesStringId.ChoiceNone,
        (AreaPropertyFieldId.PlayerVsPlayer, 1) => AreaPropertiesStringId.ChoiceParty,
        (AreaPropertyFieldId.PlayerVsPlayer, 2) => AreaPropertiesStringId.ChoiceFull,
        (AreaPropertyFieldId.PlayerVsPlayer, 3) => AreaPropertiesStringId.ChoiceServerDefault,
        (AreaPropertyFieldId.WindPower, 1) => AreaPropertiesStringId.ChoiceWindWeak,
        (AreaPropertyFieldId.WindPower, 2) => AreaPropertiesStringId.ChoiceWindStrong,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, $"No caption for {id}."),
    });


    private static AreaPropertiesTexts LoadEnglish()
    {
        using var stream = typeof(AreaPropertiesTexts).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("The area Properties string catalog is missing.");
        var values = JsonSerializer.Deserialize<Dictionary<AreaPropertiesStringId, string>>(stream)
            ?? throw new InvalidOperationException("The area Properties string catalog is null.");
        return new(values);
    }
}
