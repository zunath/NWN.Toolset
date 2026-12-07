using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Authoring.Areas.Properties;
using Nwn.Authoring.Behaviors;
using Nwn.Authoring.Documents.NimGff;

namespace Nwn.Authoring.Tests.Areas.Properties;

[TestClass]
public sealed class AreaPropertyCatalogTests
{
    [TestMethod]
    public void CatalogDeclaresEveryNativeAreaFieldOnceWithTheVerifiedStorageType()
    {
        var fields = AreaPropertyCatalog.Groups.SelectMany(group => group.Fields).ToArray();

        // Flags stays in the enum for stored ids but is edited as the Interior/Underground/Natural bits.
        Assert.AreEqual(Enum.GetValues<AreaPropertyFieldId>().Length - 1, fields.Length);
        Assert.IsFalse(fields.Any(field => field.Id == AreaPropertyFieldId.Flags));
        Assert.AreEqual(fields.Length, fields.Select(field => field.Id).Distinct().Count());
        Assert.AreEqual(fields.Length, fields
            .Select(field => (field.ParentStruct, field.NativeName, field.BitMask)).Distinct().Count());

        AssertField(AreaPropertyFieldId.Name, GffFieldType.CExoLocString, BehaviorFieldKind.LocalizedText, writable: true);
        AssertField(AreaPropertyFieldId.Interior, GffFieldType.Dword, BehaviorFieldKind.Integer, writable: true, nativeName: "Flags");
        AssertField(AreaPropertyFieldId.PlayerVsPlayer, GffFieldType.Byte, BehaviorFieldKind.Integer, writable: true);
        AssertField(AreaPropertyFieldId.SunAmbientColor, GffFieldType.Dword, BehaviorFieldKind.Integer, writable: true);
        AssertField(AreaPropertyFieldId.FogClipDist, GffFieldType.Float, BehaviorFieldKind.Float, writable: true);
        AssertField(AreaPropertyFieldId.LoadScreenID, GffFieldType.Word, BehaviorFieldKind.Integer, writable: true);

        foreach (var id in new[]
        {
            AreaPropertyFieldId.ResRef, AreaPropertyFieldId.Tileset,
            AreaPropertyFieldId.Width, AreaPropertyFieldId.Height,
        })
        {
            Assert.IsTrue(AreaPropertyCatalog.Groups.SelectMany(group => group.Fields)
                .Single(field => field.Id == id).IsReadOnly, id.ToString());
        }
    }

    [TestMethod]
    public void OnlyTheSixLightAndFogColoursAreMarkedAsColours()
    {
        var colours = AreaPropertyCatalog.Groups.SelectMany(group => group.Fields)
            .Where(field => field.IsColor)
            .Select(field => field.Id)
            .ToArray();

        CollectionAssert.AreEquivalent(
            new[]
            {
                AreaPropertyFieldId.SunAmbientColor, AreaPropertyFieldId.SunDiffuseColor,
                AreaPropertyFieldId.MoonAmbientColor, AreaPropertyFieldId.MoonDiffuseColor,
                AreaPropertyFieldId.SunFogColor, AreaPropertyFieldId.MoonFogColor,
            },
            colours);
    }

    private static void AssertField(
        AreaPropertyFieldId id,
        GffFieldType type,
        BehaviorFieldKind kind,
        bool writable,
        string? nativeName = null)
    {
        var field = AreaPropertyCatalog.Groups.SelectMany(group => group.Fields).Single(row => row.Id == id);
        Assert.AreEqual(type, field.FieldType, id.ToString());
        Assert.AreEqual(kind, field.Kind, id.ToString());
        Assert.AreEqual(!writable, field.IsReadOnly, id.ToString());
        Assert.AreEqual(nativeName ?? id.ToString(), field.NativeName, id.ToString());
    }

    [TestMethod]
    public void GroupsFollowTheBuilderOrderAndOnlyAudioLivesInTheInstancesDocument()
    {
        CollectionAssert.AreEqual(
            new[]
            {
                AreaPropertyGroupId.Identity, AreaPropertyGroupId.Flags, AreaPropertyGroupId.Lighting,
                AreaPropertyGroupId.Weather, AreaPropertyGroupId.Audio, AreaPropertyGroupId.Scripts,
                AreaPropertyGroupId.Loading,
            },
            AreaPropertyCatalog.Groups.Select(group => group.Id).ToArray());
        CollectionAssert.AreEqual(
            new[] { AreaPropertyGroupId.Audio },
            AreaPropertyCatalog.Groups.Where(group => group.Document == AreaPropertyDocumentKind.Instances)
                .Select(group => group.Id).ToArray());
    }

    [TestMethod]
    public void AudioFieldsAreIntsInsideTheAreaPropertiesStructAsTheModuleStoresThem()
    {
        var audio = AreaPropertyCatalog.Groups.Single(group => group.Id == AreaPropertyGroupId.Audio).Fields;

        Assert.AreEqual(9, audio.Count);
        foreach (var field in audio)
        {
            Assert.AreEqual(GffFieldType.Int, field.FieldType, field.NativeName);
            Assert.AreEqual("AreaProperties", field.ParentStruct, field.NativeName);
            Assert.AreEqual(100u, field.ParentStructId, field.NativeName);
        }

        CollectionAssert.AreEquivalent(
            new[] { "AmbientSndDayVol", "AmbientSndNitVol" },
            audio.Where(field => field.Maximum == 127).Select(field => field.NativeName).ToArray());
        CollectionAssert.AreEquivalent(
            new[] { "MusicDay", "MusicNight", "MusicBattle", "AmbientSndDay", "AmbientSndNight" },
            audio.Where(field => field.HasAudioPreview).Select(field => field.NativeName).ToArray());
    }

    [TestMethod]
    public void FlagBitsWeatherAndEnvironmentFieldsDeclareTheirEditors()
    {
        var fields = AreaPropertyCatalog.Groups.SelectMany(group => group.Fields).ToDictionary(field => field.Id);

        Assert.AreEqual(1, fields[AreaPropertyFieldId.Interior].BitMask);
        Assert.AreEqual(2, fields[AreaPropertyFieldId.Underground].BitMask);
        Assert.AreEqual(4, fields[AreaPropertyFieldId.Natural].BitMask);
        CollectionAssert.AreEqual(new long[] { 0, 1, 2, 3 }, fields[AreaPropertyFieldId.PlayerVsPlayer].FixedChoices!.ToArray());
        CollectionAssert.AreEqual(new long[] { 0, 1, 2 }, fields[AreaPropertyFieldId.WindPower].FixedChoices!.ToArray());
        foreach (var id in new[] { AreaPropertyFieldId.ChanceRain, AreaPropertyFieldId.ChanceSnow, AreaPropertyFieldId.ChanceLightning })
            Assert.AreEqual((0L, 100L, "%"), (fields[id].Minimum, fields[id].Maximum, fields[id].Suffix), id.ToString());
        Assert.AreEqual(GffFieldType.Byte, fields[AreaPropertyFieldId.ShadowOpacity].FieldType);
        Assert.AreEqual(15, fields[AreaPropertyFieldId.SunFogAmount].Maximum);
        Assert.AreEqual(GffFieldType.Int, fields[AreaPropertyFieldId.ModSpotCheck].FieldType);
        Assert.IsTrue(fields[AreaPropertyFieldId.OnEnter].IsScript);
        Assert.IsTrue(fields[AreaPropertyFieldId.Comments].IsMultiline);
    }
}
