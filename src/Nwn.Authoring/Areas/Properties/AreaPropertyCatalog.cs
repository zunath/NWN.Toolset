using Nwn.Authoring.Behaviors;
using Nwn.Authoring.Documents.NimGff;

namespace Nwn.Authoring.Areas.Properties;

public static class AreaPropertyCatalog
{
    /// <summary>The GIT root struct that holds the area's ambient sound and music settings.</summary>
    public const string AreaPropertiesStruct = "AreaProperties";

    /// <summary>The struct id nwn_gff writes for <see cref="AreaPropertiesStruct"/>.</summary>
    public const uint AreaPropertiesStructId = 100;

    public static IReadOnlyList<AreaPropertyGroup> Groups { get; } =
    [
        new(AreaPropertyGroupId.Identity,
        [
            new(AreaPropertyFieldId.Name, nameof(AreaPropertyFieldId.Name), BehaviorFieldKind.LocalizedText, GffFieldType.CExoLocString, MaxLength: 512),
            new(AreaPropertyFieldId.Tag, nameof(AreaPropertyFieldId.Tag), BehaviorFieldKind.Text, GffFieldType.CExoString),
            new(AreaPropertyFieldId.ResRef, nameof(AreaPropertyFieldId.ResRef), BehaviorFieldKind.Text, GffFieldType.ResRef, IsReadOnly: true),
            new(AreaPropertyFieldId.Tileset, nameof(AreaPropertyFieldId.Tileset), BehaviorFieldKind.Text, GffFieldType.ResRef, IsReadOnly: true),
            new(AreaPropertyFieldId.Width, nameof(AreaPropertyFieldId.Width), BehaviorFieldKind.Integer, GffFieldType.Int, IsReadOnly: true),
            new(AreaPropertyFieldId.Height, nameof(AreaPropertyFieldId.Height), BehaviorFieldKind.Integer, GffFieldType.Int, IsReadOnly: true),
            new(AreaPropertyFieldId.Comments, nameof(AreaPropertyFieldId.Comments), BehaviorFieldKind.Text, GffFieldType.CExoString, IsMultiline: true),
        ]),
        new(AreaPropertyGroupId.Flags,
        [
            new(AreaPropertyFieldId.Interior, "Flags", BehaviorFieldKind.Integer, GffFieldType.Dword, BitMask: 1),
            new(AreaPropertyFieldId.Underground, "Flags", BehaviorFieldKind.Integer, GffFieldType.Dword, BitMask: 2),
            new(AreaPropertyFieldId.Natural, "Flags", BehaviorFieldKind.Integer, GffFieldType.Dword, BitMask: 4),
            new(AreaPropertyFieldId.NoRest, nameof(AreaPropertyFieldId.NoRest), BehaviorFieldKind.Check, GffFieldType.Byte),
            new(AreaPropertyFieldId.PlayerVsPlayer, nameof(AreaPropertyFieldId.PlayerVsPlayer), BehaviorFieldKind.Integer, GffFieldType.Byte, FixedChoices: [0, 1, 2, 3]),
            new(AreaPropertyFieldId.ModSpotCheck, nameof(AreaPropertyFieldId.ModSpotCheck), BehaviorFieldKind.Integer, GffFieldType.Int),
            new(AreaPropertyFieldId.ModListenCheck, nameof(AreaPropertyFieldId.ModListenCheck), BehaviorFieldKind.Integer, GffFieldType.Int),
        ]),
        new(AreaPropertyGroupId.Lighting,
        [
            new(AreaPropertyFieldId.LightingScheme, nameof(AreaPropertyFieldId.LightingScheme), BehaviorFieldKind.Integer, GffFieldType.Byte),
            new(AreaPropertyFieldId.SkyBox, nameof(AreaPropertyFieldId.SkyBox), BehaviorFieldKind.Integer, GffFieldType.Byte),
            new(AreaPropertyFieldId.DayNightCycle, nameof(AreaPropertyFieldId.DayNightCycle), BehaviorFieldKind.Check, GffFieldType.Byte),
            new(AreaPropertyFieldId.IsNight, nameof(AreaPropertyFieldId.IsNight), BehaviorFieldKind.Check, GffFieldType.Byte),
            new(AreaPropertyFieldId.SunAmbientColor, nameof(AreaPropertyFieldId.SunAmbientColor), BehaviorFieldKind.Integer, GffFieldType.Dword, IsColor: true),
            new(AreaPropertyFieldId.SunDiffuseColor, nameof(AreaPropertyFieldId.SunDiffuseColor), BehaviorFieldKind.Integer, GffFieldType.Dword, IsColor: true),
            new(AreaPropertyFieldId.SunFogColor, nameof(AreaPropertyFieldId.SunFogColor), BehaviorFieldKind.Integer, GffFieldType.Dword, IsColor: true),
            new(AreaPropertyFieldId.SunShadows, nameof(AreaPropertyFieldId.SunShadows), BehaviorFieldKind.Check, GffFieldType.Byte),
            new(AreaPropertyFieldId.SunFogAmount, nameof(AreaPropertyFieldId.SunFogAmount), BehaviorFieldKind.Integer, GffFieldType.Byte, Minimum: 0, Maximum: 15),
            new(AreaPropertyFieldId.MoonAmbientColor, nameof(AreaPropertyFieldId.MoonAmbientColor), BehaviorFieldKind.Integer, GffFieldType.Dword, IsColor: true),
            new(AreaPropertyFieldId.MoonDiffuseColor, nameof(AreaPropertyFieldId.MoonDiffuseColor), BehaviorFieldKind.Integer, GffFieldType.Dword, IsColor: true),
            new(AreaPropertyFieldId.MoonFogColor, nameof(AreaPropertyFieldId.MoonFogColor), BehaviorFieldKind.Integer, GffFieldType.Dword, IsColor: true),
            new(AreaPropertyFieldId.MoonShadows, nameof(AreaPropertyFieldId.MoonShadows), BehaviorFieldKind.Check, GffFieldType.Byte),
            new(AreaPropertyFieldId.MoonFogAmount, nameof(AreaPropertyFieldId.MoonFogAmount), BehaviorFieldKind.Integer, GffFieldType.Byte, Minimum: 0, Maximum: 15),
            new(AreaPropertyFieldId.FogClipDist, nameof(AreaPropertyFieldId.FogClipDist), BehaviorFieldKind.Float, GffFieldType.Float),
            new(AreaPropertyFieldId.ShadowOpacity, nameof(AreaPropertyFieldId.ShadowOpacity), BehaviorFieldKind.Integer, GffFieldType.Byte, Minimum: 0, Maximum: 100, Suffix: "%"),
        ]),
        new(AreaPropertyGroupId.Weather,
        [
            new(AreaPropertyFieldId.ChanceRain, nameof(AreaPropertyFieldId.ChanceRain), BehaviorFieldKind.Integer, GffFieldType.Int, Minimum: 0, Maximum: 100, Suffix: "%"),
            new(AreaPropertyFieldId.ChanceSnow, nameof(AreaPropertyFieldId.ChanceSnow), BehaviorFieldKind.Integer, GffFieldType.Int, Minimum: 0, Maximum: 100, Suffix: "%"),
            new(AreaPropertyFieldId.ChanceLightning, nameof(AreaPropertyFieldId.ChanceLightning), BehaviorFieldKind.Integer, GffFieldType.Int, Minimum: 0, Maximum: 100, Suffix: "%"),
            new(AreaPropertyFieldId.WindPower, nameof(AreaPropertyFieldId.WindPower), BehaviorFieldKind.Integer, GffFieldType.Int, FixedChoices: [0, 1, 2]),
        ]),
        new(AreaPropertyGroupId.Audio,
        [
            new(AreaPropertyFieldId.MusicDay, nameof(AreaPropertyFieldId.MusicDay), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId, HasAudioPreview: true),
            new(AreaPropertyFieldId.MusicNight, nameof(AreaPropertyFieldId.MusicNight), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId, HasAudioPreview: true),
            new(AreaPropertyFieldId.MusicBattle, nameof(AreaPropertyFieldId.MusicBattle), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId, HasAudioPreview: true),
            new(AreaPropertyFieldId.MusicDelay, nameof(AreaPropertyFieldId.MusicDelay), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId),
            new(AreaPropertyFieldId.AmbientSndDay, nameof(AreaPropertyFieldId.AmbientSndDay), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId, HasAudioPreview: true),
            new(AreaPropertyFieldId.AmbientSndNight, nameof(AreaPropertyFieldId.AmbientSndNight), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId, HasAudioPreview: true),
            new(AreaPropertyFieldId.AmbientSndDayVol, nameof(AreaPropertyFieldId.AmbientSndDayVol), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId, Minimum: 0, Maximum: 127),
            new(AreaPropertyFieldId.AmbientSndNitVol, nameof(AreaPropertyFieldId.AmbientSndNitVol), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId, Minimum: 0, Maximum: 127),
            new(AreaPropertyFieldId.EnvAudio, nameof(AreaPropertyFieldId.EnvAudio), BehaviorFieldKind.Integer, GffFieldType.Int, ParentStruct: AreaPropertiesStruct, ParentStructId: AreaPropertiesStructId),
        ], AreaPropertyDocumentKind.Instances),
        new(AreaPropertyGroupId.Scripts,
        [
            new(AreaPropertyFieldId.OnEnter, nameof(AreaPropertyFieldId.OnEnter), BehaviorFieldKind.Text, GffFieldType.ResRef, IsScript: true),
            new(AreaPropertyFieldId.OnExit, nameof(AreaPropertyFieldId.OnExit), BehaviorFieldKind.Text, GffFieldType.ResRef, IsScript: true),
            new(AreaPropertyFieldId.OnHeartbeat, nameof(AreaPropertyFieldId.OnHeartbeat), BehaviorFieldKind.Text, GffFieldType.ResRef, IsScript: true),
            new(AreaPropertyFieldId.OnUserDefined, nameof(AreaPropertyFieldId.OnUserDefined), BehaviorFieldKind.Text, GffFieldType.ResRef, IsScript: true),
        ]),
        new(AreaPropertyGroupId.Loading,
        [
            new(AreaPropertyFieldId.LoadScreenID, nameof(AreaPropertyFieldId.LoadScreenID), BehaviorFieldKind.Integer, GffFieldType.Word),
        ]),
    ];
}
