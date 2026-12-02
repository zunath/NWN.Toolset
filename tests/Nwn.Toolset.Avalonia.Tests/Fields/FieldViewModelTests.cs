using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Fields;
using Nwn.Formats.Tlk;
using Nwn.Toolset.Avalonia.Fields;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Fields;

[TestClass]
public sealed class FieldViewModelTests
{
    [TestMethod]
    public void EditsRunThroughTheHostTransactionAndCreateAbsentFieldsWithTheirNativeType()
    {
        var document = NativeTestDocuments.Create("ARE ");
        var descriptions = new List<string>();
        var context = new EditorFieldContext(document, (description, mutation) =>
        {
            descriptions.Add(description);
            mutation();
            return true;
        });

        var text = (TextFieldViewModel)FieldViewModelFactory.Create(Descriptor("Tag", EditorKind.Text, GffFieldType.CExoString), context);
        var number = (IntegerFieldViewModel)FieldViewModelFactory.Create(Descriptor("WindPower", EditorKind.Integer, GffFieldType.Int), context);
        var check = (CheckFieldViewModel)FieldViewModelFactory.Create(Descriptor("NoRest", EditorKind.Check, GffFieldType.Byte), context);
        var single = (FloatFieldViewModel)FieldViewModelFactory.Create(Descriptor("FogClipDist", EditorKind.Float, GffFieldType.Float), context);

        text.Text = "area_tag";
        number.Value = 2;
        check.IsChecked = true;
        single.Value = 45.5;

        Assert.AreEqual("area_tag", document.Root.Get("Tag").GetString());
        Assert.AreEqual(GffFieldType.Int, document.Root.Get("WindPower").Type);
        Assert.AreEqual(2L, document.Root.Get("WindPower").GetInteger());
        Assert.AreEqual(1L, document.Root.Get("NoRest").GetInteger());
        Assert.AreEqual(45.5f, document.Root.Get("FogClipDist").GetSingle());
        CollectionAssert.AreEqual(
            new[] { "Change Tag", "Change WindPower", "Toggle NoRest", "Change FogClipDist" },
            descriptions);
    }

    [TestMethod]
    public void ARefusedEditReloadsTheStoredValue()
    {
        var document = NativeTestDocuments.Create("ARE ");
        document.Root.Add("WindPower", NativeTestDocuments.Integer(GffFieldType.Int, 1));
        var context = new EditorFieldContext(document, (_, _) => false);
        var number = (IntegerFieldViewModel)FieldViewModelFactory.Create(Descriptor("WindPower", EditorKind.Integer, GffFieldType.Int), context);

        number.Value = 9;

        Assert.AreEqual(1L, number.Value);
        Assert.AreEqual(1L, document.Root.Get("WindPower").GetInteger());
    }

    [TestMethod]
    public void LocalizedFieldsShowTheStrRefAsAWatermarkAndOnlyOpenCustomRows()
    {
        var custom = TlkTable.CustomStrRefBase + 42;
        var document = NativeTestDocuments.Parse(
            """{"__data_type":"ARE ","Name":{"id":""" + custom + ""","type":"cexolocstring","value":{}}}""");
        uint? opened = null;
        var context = new EditorFieldContext(document, (_, mutation) => { mutation(); return true; },
            strRef => strRef == custom ? "Resolved name" : null, strRef => opened = strRef);
        var field = (LocStringFieldViewModel)FieldViewModelFactory.Create(
            Descriptor("Name", EditorKind.LocString, GffFieldType.CExoLocString), context);

        Assert.AreEqual(string.Empty, field.Text);
        Assert.AreEqual($"strref {custom} - “Resolved name”", field.StrRefDisplay);
        Assert.IsTrue(field.CanOpenTlkRow);
        field.OpenTlkRowCommand.Execute(null);
        Assert.AreEqual(custom, opened);

        var narrowed = new EditorFieldContext(document, (_, _) => true, null, _ => { }, _ => false);
        var refused = (LocStringFieldViewModel)FieldViewModelFactory.Create(
            Descriptor("Name", EditorKind.LocString, GffFieldType.CExoLocString), narrowed);
        Assert.IsFalse(refused.CanOpenTlkRow, "The host's TLK predicate narrows which rows can be opened.");
    }

    [TestMethod]
    public void DropdownsOfferAnUnsetChoiceAndKeepUnavailableLookupsReadOnly()
    {
        var document = NativeTestDocuments.Create("ARE ");
        document.Root.Add("SkyBox", NativeTestDocuments.Integer(GffFieldType.Byte, 2));
        var context = new EditorFieldContext(document, (_, mutation) => { mutation(); return true; });
        var options = new[] { new LookupOption(1, "Grass"), new LookupOption(2, "Desert") };
        var dropdown = (DropdownFieldViewModel)FieldViewModelFactory.Create(
            new FieldDescriptor
            {
                Label = "Sky Box", FieldName = "SkyBox", Kind = EditorKind.TwoDaDropdown,
                FieldType = GffFieldType.Byte, LookupKey = "skyboxes"
            },
            context,
            key => key == "skyboxes" ? options : []);

        Assert.AreEqual(3, dropdown.Options.Count);
        Assert.AreEqual(255L, dropdown.Options[0].Id);
        Assert.AreEqual("(None)", dropdown.Options[0].Display);
        Assert.AreEqual("Desert", dropdown.SelectedOption!.Display);
        dropdown.SelectedOption = dropdown.Options[1];
        Assert.AreEqual(1L, document.Root.Get("SkyBox").GetInteger());

        dropdown.RefreshOptions([]);
        Assert.IsFalse(dropdown.HasOptions);
        Assert.AreEqual(1L, dropdown.RawValue);
        Assert.AreEqual("2DA metadata unavailable. The stored value is shown read-only.", dropdown.LookupUnavailableMessage);
    }

    [TestMethod]
    public void ScriptSlotsReportScriptsTheHostDoesNotHave()
    {
        var document = NativeTestDocuments.Create("UTD ");
        var context = new EditorFieldContext(document, (_, mutation) => { mutation(); return true; });
        var host = new ScriptHost();
        var script = (ScriptFieldViewModel)FieldViewModelFactory.Create(
            Descriptor("OnOpen", EditorKind.ScriptSlot, GffFieldType.ResRef), context, scriptSlotHost: host);

        script.Text = "missing_script";
        Assert.IsTrue(script.IsMissing);
        Assert.AreEqual("'missing_script' does not exist in this module.", script.MissingMessage);
        script.Text = "known";
        Assert.IsFalse(script.IsMissing);
        script.OpenScriptCommand.Execute(null);
        Assert.AreEqual("known", host.Opened);
    }

    [TestMethod]
    public void ColourFieldsShowThePackedEngineColourAsRgbHex()
    {
        var document = NativeTestDocuments.Create("ARE ");
        // 0x00C86485 is blue C8, green 64, red 85 in the engine's 0x00BBGGRR packing.
        document.Root.Add("MoonDiffuseColor", NativeTestDocuments.Integer(GffFieldType.Dword, 0x00C86485));
        var context = new EditorFieldContext(document, (_, mutation) => { mutation(); return true; });

        var colour = (ColorFieldViewModel)FieldViewModelFactory.Create(
            Descriptor("MoonDiffuseColor", EditorKind.Color, GffFieldType.Dword), context);

        Assert.AreEqual("#8564C8", colour.Hex);
        Assert.AreEqual(global::Avalonia.Media.Color.FromRgb(0x85, 0x64, 0xC8), colour.Color);
        Assert.AreEqual(0x00C86485u, colour.PackedValue);
    }

    [TestMethod]
    public void TypedHexWritesTheEngineByteOrderAndPartialTextWritesNothing()
    {
        var document = NativeTestDocuments.Create("ARE ");
        var descriptions = new List<string>();
        var context = new EditorFieldContext(document, (description, mutation) =>
        {
            descriptions.Add(description);
            mutation();
            return true;
        });
        var colour = (ColorFieldViewModel)FieldViewModelFactory.Create(
            Descriptor("SunAmbientColor", EditorKind.Color, GffFieldType.Dword), context);

        colour.Hex = "#FF";
        Assert.IsTrue(colour.IsHexInvalid);
        Assert.IsNull(document.Root.GetOrNull("SunAmbientColor"));

        colour.Hex = "ffa040";

        Assert.IsFalse(colour.IsHexInvalid);
        Assert.AreEqual(GffFieldType.Dword, document.Root.Get("SunAmbientColor").Type);
        Assert.AreEqual(0x0040A0FFL, document.Root.Get("SunAmbientColor").GetInteger());
        Assert.AreEqual("ffa040", colour.Hex, "Text the builder typed stays as typed.");
        CollectionAssert.AreEqual(new[] { "Change SunAmbientColor" }, descriptions);
    }

    [TestMethod]
    public void ThePickerWritesOnceWhenFlushedAndARefreshDropsAnUnwrittenPick()
    {
        var document = NativeTestDocuments.Create("ARE ");
        document.Root.Add("SunDiffuseColor", NativeTestDocuments.Integer(GffFieldType.Dword, 0x00FFFFFF));
        var edits = 0;
        var context = new EditorFieldContext(document, (_, mutation) => { edits++; mutation(); return true; });
        var colour = (ColorFieldViewModel)FieldViewModelFactory.Create(
            Descriptor("SunDiffuseColor", EditorKind.Color, GffFieldType.Dword), context);

        colour.PickerColor = global::Avalonia.Media.Color.FromArgb(0x80, 0x10, 0x20, 0x30);
        colour.PickerColor = global::Avalonia.Media.Color.FromRgb(0x11, 0x22, 0x33);
        Assert.AreEqual(0, edits, "The picker waits for the colour to settle.");

        colour.CommitPickerColor();

        Assert.AreEqual(1, edits);
        Assert.AreEqual(0x00332211L, document.Root.Get("SunDiffuseColor").GetInteger());
        Assert.AreEqual("#112233", colour.Hex);

        colour.PickerColor = global::Avalonia.Media.Color.FromRgb(0x44, 0x55, 0x66);
        colour.RefreshFromDocument();
        colour.CommitPickerColor();
        Assert.AreEqual(1, edits, "Undo or reload discards a pick that was never written.");
        Assert.AreEqual(global::Avalonia.Media.Color.FromRgb(0x11, 0x22, 0x33), colour.PickerColor);
    }

    [TestMethod]
    public void ARefusedColourEditReloadsTheStoredColour()
    {
        var document = NativeTestDocuments.Create("ARE ");
        document.Root.Add("SunAmbientColor", NativeTestDocuments.Integer(GffFieldType.Dword, 0x000000FF));
        var context = new EditorFieldContext(document, (_, _) => false);
        var colour = (ColorFieldViewModel)FieldViewModelFactory.Create(
            Descriptor("SunAmbientColor", EditorKind.Color, GffFieldType.Dword), context);

        colour.Hex = "#00FF00";

        Assert.AreEqual("#FF0000", colour.Hex);
        Assert.AreEqual(0x000000FFL, document.Root.Get("SunAmbientColor").GetInteger());
    }

    private static FieldDescriptor Descriptor(string name, EditorKind kind, GffFieldType type) => new()
    {
        Label = name, FieldName = name, Kind = kind, FieldType = type
    };

    private sealed class ScriptHost : IScriptSlotHost
    {
        public string? Opened { get; private set; }

        public bool ScriptExists(string resRef) => resRef == "known";

        public void OpenScript(string resRef) => Opened = resRef;

        public Task<string?> PickScriptAsync(string current) => Task.FromResult<string?>(null);
    }
}
