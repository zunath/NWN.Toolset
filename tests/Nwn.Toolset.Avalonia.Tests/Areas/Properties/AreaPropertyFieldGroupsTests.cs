using Nwn.Authoring.Areas.Properties;
using Nwn.Authoring.Fields;
using Nwn.Toolset.Avalonia.Areas.Properties;
using Nwn.Toolset.Avalonia.Fields;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Areas.Properties;

[TestClass]
public sealed class AreaPropertyFieldGroupsTests
{
    [TestMethod]
    public void TheProjectionFollowsTheNativeCatalogExactly()
    {
        var groups = AreaPropertyFieldGroups.Describe(AreaPropertiesTexts.English);

        CollectionAssert.AreEqual(
            new[] { "General", "Environment", "Lighting", "Weather", "Audio", "Scripts", "Loading" },
            groups.Select(group => group.Title).ToArray());
        var shared = AreaPropertyCatalog.Groups.SelectMany(group => group.Fields).ToArray();
        var projected = groups.SelectMany(group => group.Fields).ToArray();
        CollectionAssert.AreEqual(shared.Select(field => field.NativeName).ToArray(),
            projected.Select(field => field.FieldName).ToArray());
        for (var i = 0; i < shared.Length; i++)
        {
            var field = shared[i];
            var descriptor = projected[i];
            Assert.AreEqual(field.FieldType, descriptor.FieldType, field.NativeName);
            Assert.AreEqual(field.IsReadOnly, descriptor.IsReadOnly, field.NativeName);
        }

        var name = projected.Single(field => field.FieldName == "Name");
        Assert.AreEqual(EditorKind.LocString, name.Kind);
        Assert.AreEqual("Fog Clip Distance", projected.Single(field => field.FieldName == "FogClipDist").Label);
        Assert.AreEqual("The ResRef. Matches the file name.", projected.Single(field => field.FieldName == "ResRef").Description);
        Assert.AreEqual(EditorKind.Integer, projected.Single(field => field.FieldName == "SkyBox").Kind);
        foreach (var color in new[] { "SunAmbientColor", "SunDiffuseColor", "MoonAmbientColor", "MoonDiffuseColor" })
            Assert.AreEqual(EditorKind.Color, projected.Single(field => field.FieldName == color).Kind, color);
        Assert.AreEqual(EditorKind.Slider, projected.Single(field => field.FieldName == "SunFogAmount").Kind);
    }

    [TestMethod]
    public void HostChoicesTurnNumbersIntoDropdownsAndPolicyHidesOrLocksFields()
    {
        var choices = new FakeAreaPropertyChoiceSource();
        choices.Choices[AreaPropertyFieldId.SkyBox] = [new LookupOption(3, "Desert")];
        var policy = new AreaPropertyFieldPolicy(
            new HashSet<AreaPropertyFieldId> { AreaPropertyFieldId.Name },
            new HashSet<AreaPropertyFieldId> { AreaPropertyFieldId.Tag });
        using var documents = NativeTestDocuments.CreateArea();
        var context = new EditorFieldContext(documents.Area.Document, documents.ExecuteArea);

        var groups = AreaPropertyFieldGroups.Create(context, AreaPropertiesTexts.English, choices, policy);
        var fields = groups.SelectMany(group => group.Fields).ToArray();

        Assert.IsFalse(fields.Any(field => field.Descriptor.FieldName == "Name"));
        Assert.IsTrue(fields.Single(field => field.Descriptor.FieldName == "Tag").IsReadOnly);
        var sky = (DropdownFieldViewModel)fields.Single(field => field.Descriptor.FieldName == "SkyBox");
        Assert.AreEqual("Desert", sky.Options.Single(option => option.Id == 3).Display);
        Assert.AreEqual(1, sky.Options.Count, "no unset sentinel row beside the host's choices");
        sky.SelectedOption = sky.Options.Single(option => option.Id == 3);
        Assert.AreEqual(3L, documents.Area.Document.Root.Get("SkyBox").GetInteger());
        Assert.IsTrue(documents.UndoArea());
        Assert.IsNull(documents.Area.Document.Root.GetOrNull("SkyBox"));
    }


    [TestMethod]
    public void ThePageRefreshesFieldsAfterUndoAndReResolvesChoices()
    {
        var choices = new FakeAreaPropertyChoiceSource();
        choices.Choices[AreaPropertyFieldId.LoadScreenID] = [new LookupOption(1, "Old")];
        using var documents = NativeTestDocuments.CreateArea();
        var page = new AreaPropertiesPageViewModel(
            new EditorFieldContext(documents.Area.Document, documents.ExecuteArea), choices: choices);
        var wind = (IntegerFieldViewModel)page.AreaPropertyGroups.SelectMany(group => group.Fields)
            .Single(field => field.Descriptor.FieldName == "ModSpotCheck");

        wind.Value = 2;
        documents.UndoArea();
        page.RefreshAreaPropertyFields();
        Assert.AreEqual(0L, wind.Value);

        choices.Choices[AreaPropertyFieldId.LoadScreenID] = [new LookupOption(1, "Renamed")];
        page.RefreshTlkLabels();
        var loading = (DropdownFieldViewModel)page.AreaPropertyGroups.SelectMany(group => group.Fields)
            .Single(field => field.Descriptor.FieldName == "LoadScreenID");
        Assert.AreEqual("Renamed", loading.Options.Single(option => option.Id == 1).Display);
        Assert.AreEqual("Area Properties", page.AreaPropertiesHeader);
    }

    [TestMethod]
    public void BitTogglesFixedChoicesAndSlidersCoverTheEnvironmentAndWeatherSettings()
    {
        using var documents = NativeTestDocuments.CreateArea(NativeTestDocuments.Parse(
            """{"__data_type":"ARE ","Flags":{"type":"dword","value":9},"ChanceRain":{"type":"int","value":40}}"""));
        var groups = AreaPropertyFieldGroups.Create(
            new EditorFieldContext(documents.Area.Document, documents.ExecuteArea), AreaPropertiesTexts.English);
        var fields = groups.SelectMany(group => group.Fields).ToArray();

        var interior = (BitToggleFieldViewModel)fields.Single(field => field.Descriptor.BitMask == 1);
        var underground = (BitToggleFieldViewModel)fields.Single(field => field.Descriptor.BitMask == 2);
        Assert.AreEqual("Exterior", interior.OffLabel);
        Assert.AreEqual("Interior", interior.OnLabel);
        Assert.IsTrue(interior.IsOn);
        Assert.IsFalse(underground.IsOn);
        underground.IsOn = true;
        Assert.AreEqual(11L, documents.Area.Document.Root.Get("Flags").GetInteger());
        Assert.IsTrue(documents.UndoArea());
        Assert.AreEqual(9L, documents.Area.Document.Root.Get("Flags").GetInteger());

        var pvp = (DropdownFieldViewModel)fields.Single(field => field.Descriptor.FieldName == "PlayerVsPlayer");
        CollectionAssert.AreEqual(
            new[] { "None", "Party", "Full", "Server default" }, pvp.Options.Select(option => option.Display).ToArray());
        var wind = (DropdownFieldViewModel)fields.Single(field => field.Descriptor.FieldName == "WindPower");
        CollectionAssert.AreEqual(new[] { "None", "Weak", "Strong" }, wind.Options.Select(option => option.Display).ToArray());
        wind.SelectedOption = wind.Options.Single(option => option.Id == 2);
        Assert.AreEqual(2L, documents.Area.Document.Root.Get("WindPower").GetInteger());

        var rain = (SliderFieldViewModel)fields.Single(field => field.Descriptor.FieldName == "ChanceRain");
        Assert.AreEqual(40L, rain.Value);
        Assert.AreEqual("%", rain.Suffix);
        rain.Value = 400;
        Assert.AreEqual(100L, rain.Value);
        rain.CommitPending();
        Assert.AreEqual(100L, documents.Area.Document.Root.Get("ChanceRain").GetInteger());
    }

    [TestMethod]
    public void TheAudioGroupExistsOnlyWithTheInstancesContextAndEditsTheGitStruct()
    {
        var choices = new FakeAreaPropertyChoiceSource();
        choices.Choices[AreaPropertyFieldId.MusicDay] = [new LookupOption(57, "Calm"), new LookupOption(570, "Tense")];
        using var documents = NativeTestDocuments.CreateArea();
        var area = new EditorFieldContext(documents.Area.Document, documents.ExecuteArea);
        var git = new EditorFieldContext(documents.Instances.Document, documents.ExecuteInstances);

        var without = AreaPropertyFieldGroups.Create(area, AreaPropertiesTexts.English, choices);
        Assert.IsFalse(without.Any(group => group.Id == "Audio"));

        var groups = AreaPropertyFieldGroups.Create(area, AreaPropertiesTexts.English, choices, instanceContext: git);
        CollectionAssert.AreEqual(
            new[] { "Identity", "Flags", "Lighting", "Weather", "Audio", "Scripts", "Loading" },
            groups.Select(group => group.Id).ToArray());
        var audio = groups.Single(group => group.Id == "Audio");
        var music = (DropdownFieldViewModel)audio.Fields.Single(field => field.Descriptor.FieldName == "MusicDay");
        var volume = (SliderFieldViewModel)audio.Fields.Single(field => field.Descriptor.FieldName == "AmbientSndDayVol");
        Assert.IsNull(documents.Instances.Document.Root.GetOrNull("AreaProperties"), "building the page writes nothing");

        music.SelectedOption = music.Options.Single(option => option.Id == 570);
        volume.Value = 200;
        Assert.AreEqual(127L, volume.Value);
        volume.CommitPending();

        var inner = documents.Instances.Document.Root.Get("AreaProperties").Struct!;
        Assert.AreEqual(570L, inner.Get("MusicDay").GetInteger());
        Assert.AreEqual(127L, inner.Get("AmbientSndDayVol").GetInteger());
        Assert.AreEqual(0, documents.Area.Document.Root.Count, "the ARE document is untouched");
        Assert.IsTrue(documents.UndoInstances());
        Assert.IsTrue(documents.UndoInstances());
        Assert.IsNull(documents.Instances.Document.Root.GetOrNull("AreaProperties"));
    }

    [TestMethod]
    public void ScriptSlotsGetTheHostAndAudioFieldsGetPreviewButtonsOnlyWhenTheHostOffersThem()
    {
        var choices = new FakeAreaPropertyChoiceSource();
        choices.Choices[AreaPropertyFieldId.MusicDay] = [new LookupOption(1, "A"), new LookupOption(2, "B")];
        choices.Choices[AreaPropertyFieldId.EnvAudio] = [new LookupOption(1, "A")];
        var preview = new FakeAudioPreview();
        using var documents = NativeTestDocuments.CreateArea();
        var area = new EditorFieldContext(documents.Area.Document, documents.ExecuteArea);
        var git = new EditorFieldContext(documents.Instances.Document, documents.ExecuteInstances);
        var host = new FakeScriptHost();

        var fields = AreaPropertyFieldGroups.Create(
                area, AreaPropertiesTexts.English, choices, null, host, git, preview)
            .SelectMany(group => group.Fields).ToArray();

        var enter = (ScriptFieldViewModel)fields.Single(field => field.Descriptor.FieldName == "OnEnter");
        Assert.IsTrue(enter.CanBrowse);
        var music = (AudioPreviewDropdownFieldViewModel)fields.Single(field => field.Descriptor.FieldName == "MusicDay");
        Assert.IsFalse(fields.Single(field => field.Descriptor.FieldName == "EnvAudio") is AudioPreviewDropdownFieldViewModel);
        Assert.IsTrue(music.IsPreviewAvailable);
        Assert.AreEqual("Play", music.ButtonText);

        music.SelectedOption = music.Options.Single(option => option.Id == 2);
        music.TogglePreviewCommand.Execute(null);
        CollectionAssert.AreEqual(new[] { "play MusicDay 2" }, preview.Calls);
        Assert.AreEqual("Stop", music.ButtonText);
        Assert.AreEqual("■", music.ButtonGlyph);
        music.SelectedOption = music.Options.Single(option => option.Id == 1);
        Assert.AreEqual("Play", music.ButtonText);
        Assert.AreEqual("▶", music.ButtonGlyph);
        CollectionAssert.AreEqual(new[] { "play MusicDay 2", "stop" }, preview.Calls);
    }

    [TestMethod]
    public void RefreshAndTlkRefreshCoverGitFieldsAndLeaveFixedChoicesAlone()
    {
        var choices = new FakeAreaPropertyChoiceSource();
        choices.Choices[AreaPropertyFieldId.MusicDay] = [new LookupOption(570, "Old")];
        using var documents = NativeTestDocuments.CreateArea();
        var page = new AreaPropertiesPageViewModel(
            new EditorFieldContext(documents.Area.Document, documents.ExecuteArea), choices: choices,
            instanceContext: new EditorFieldContext(documents.Instances.Document, documents.ExecuteInstances));
        var all = page.AreaPropertyGroups.SelectMany(group => group.Fields).ToArray();
        var music = (DropdownFieldViewModel)all.Single(field => field.Descriptor.FieldName == "MusicDay");
        var delay = (IntegerFieldViewModel)all.Single(field => field.Descriptor.FieldName == "MusicDelay");

        delay.Value = 4000;
        documents.UndoInstances();
        page.RefreshAreaPropertyFields();
        Assert.AreEqual(0L, delay.Value);

        choices.Choices[AreaPropertyFieldId.MusicDay] = [new LookupOption(570, "New")];
        page.RefreshTlkLabels();
        Assert.AreEqual("New", music.Options.Single(option => option.Id == 570).Display);
        var pvp = (DropdownFieldViewModel)all.Single(field => field.Descriptor.FieldName == "PlayerVsPlayer");
        Assert.AreEqual(4, pvp.Options.Count);
    }
}
