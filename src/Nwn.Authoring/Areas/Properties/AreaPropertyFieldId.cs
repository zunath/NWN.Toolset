namespace Nwn.Authoring.Areas.Properties;

/// <remarks>
/// <see cref="Flags"/> is kept so stored ids stay valid, but the catalog no longer lists it: the
/// three bit toggles <see cref="Interior"/>, <see cref="Underground"/> and <see cref="Natural"/>
/// edit its bits individually.
/// </remarks>
public enum AreaPropertyFieldId
{
    Name, Tag, ResRef, Tileset, Width, Height, Comments, Flags, NoRest, PlayerVsPlayer,
    LightingScheme, SkyBox, DayNightCycle, IsNight, SunAmbientColor, SunDiffuseColor,
    SunShadows, SunFogAmount, MoonAmbientColor, MoonDiffuseColor, MoonShadows,
    MoonFogAmount, FogClipDist, ChanceRain, ChanceSnow, ChanceLightning, WindPower,
    LoadScreenID,
    Interior, Underground, Natural,
    SunFogColor, MoonFogColor, ShadowOpacity,
    ModSpotCheck, ModListenCheck,
    OnEnter, OnExit, OnHeartbeat, OnUserDefined,
    MusicDay, MusicNight, MusicBattle, MusicDelay,
    AmbientSndDay, AmbientSndNight, AmbientSndDayVol, AmbientSndNitVol, EnvAudio,
}
