using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Fields;

namespace Nwn.Authoring.Tests.Fields;

[TestClass]
public sealed class SchemaFieldAccessorNestedTests
{
    private const string GitWithAudio = """
        {"__data_type":"GIT ","AreaProperties":{"__struct_id":100,"type":"struct","value":{"__struct_id":100,
        "MusicDay":{"type":"int","value":570},"AmbientSndDayVol":{"type":"int","value":32}}}}
        """;

    private const string AreWithFlags = """{"__data_type":"ARE ","Flags":{"type":"dword","value":9}}""";

    private static JsonGffDocument Parse(string json) => JsonGffDocument.Parse(Encoding.UTF8.GetBytes(json));

    private static FieldDescriptor Nested(string name, EditorKind kind = EditorKind.Integer) => new()
    {
        Label = name, FieldName = name, Kind = kind, FieldType = GffFieldType.Int,
        ParentStruct = "AreaProperties", ParentStructId = 100,
    };

    private static FieldDescriptor Bit(long mask) => new()
    {
        Label = "bit", FieldName = "Flags", Kind = EditorKind.BitToggle, FieldType = GffFieldType.Dword, BitMask = mask,
    };

    [TestMethod]
    public void NestedFieldsReadAndWriteThroughTheParentStruct()
    {
        var document = Parse(GitWithAudio);

        Assert.AreEqual(570L, SchemaFieldAccessor.GetInteger(document, Nested("MusicDay")));
        SchemaFieldAccessor.SetInteger(document, Nested("MusicDay"), 12);

        Assert.AreEqual(12L, document.Root.Get("AreaProperties").Struct!.Get("MusicDay").GetInteger());
        Assert.IsNull(document.Root.GetOrNull("MusicDay"));
    }

    [TestMethod]
    public void AMissingParentStructIsReadAsZeroAndCreatedOnlyByAWrite()
    {
        var document = Parse("""{"__data_type":"GIT "}""");
        var field = Nested("MusicDelay");

        Assert.AreEqual(0L, SchemaFieldAccessor.GetInteger(document, field));
        Assert.AreEqual("", SchemaFieldAccessor.GetText(document, field));
        Assert.IsNull(document.Root.GetOrNull("AreaProperties"), "reading must not create the struct");

        SchemaFieldAccessor.SetInteger(document, field, 5);

        var created = document.Root.Get("AreaProperties");
        Assert.AreEqual(GffFieldType.Struct, created.Type);
        Assert.AreEqual(100u, created.Struct!.StructId);
        Assert.AreEqual(GffFieldType.Int, created.Struct.Get("MusicDelay").Type);
        Assert.AreEqual(5L, created.Struct.Get("MusicDelay").GetInteger());
    }

    [TestMethod]
    public void AddingAFieldToAnExistingStructKeepsTheOthers()
    {
        var document = Parse(GitWithAudio);

        SchemaFieldAccessor.SetInteger(document, Nested("EnvAudio"), 89);

        var inner = document.Root.Get("AreaProperties").Struct!;
        Assert.AreEqual(3, inner.Count);
        Assert.AreEqual(570L, inner.Get("MusicDay").GetInteger());
    }

    [TestMethod]
    public void ABitToggleReadsAndFlipsOnlyItsOwnBit()
    {
        var document = Parse(AreWithFlags);

        Assert.IsTrue(SchemaFieldAccessor.GetBit(document, Bit(1)));
        Assert.IsFalse(SchemaFieldAccessor.GetBit(document, Bit(2)));
        Assert.IsTrue(SchemaFieldAccessor.GetBit(document, Bit(8)));

        SchemaFieldAccessor.SetBit(document, Bit(2), true);
        Assert.AreEqual(11L, document.Root.Get("Flags").GetInteger());
        SchemaFieldAccessor.SetBit(document, Bit(1), false);
        Assert.AreEqual(10L, document.Root.Get("Flags").GetInteger());
        Assert.AreEqual(GffFieldType.Dword, document.Root.Get("Flags").Type);
    }

    [TestMethod]
    public void ClearingAnAlreadyClearBitWritesNothing()
    {
        var document = Parse("""{"__data_type":"ARE "}""");

        SchemaFieldAccessor.SetBit(document, Bit(4), false);

        Assert.IsNull(document.Root.GetOrNull("Flags"));
        SchemaFieldAccessor.SetBit(document, Bit(4), true);
        Assert.AreEqual(4L, document.Root.Get("Flags").GetInteger());
    }

    [TestMethod]
    public void ASliderValueIsClampedToItsRange()
    {
        var document = Parse("""{"__data_type":"ARE "}""");
        var slider = new FieldDescriptor
        {
            Label = "Rain", FieldName = "ChanceRain", Kind = EditorKind.Slider, FieldType = GffFieldType.Int,
            Minimum = 0, Maximum = 100,
        };

        SchemaFieldAccessor.SetInteger(document, slider, 250);
        Assert.AreEqual(100L, document.Root.Get("ChanceRain").GetInteger());
        SchemaFieldAccessor.SetInteger(document, slider, -4);
        Assert.AreEqual(0L, document.Root.Get("ChanceRain").GetInteger());
    }

    [TestMethod]
    public void RootFieldsBehaveAsBefore()
    {
        var document = Parse(AreWithFlags);
        var plain = new FieldDescriptor { Label = "f", FieldName = "Flags", Kind = EditorKind.Integer, FieldType = GffFieldType.Dword };

        Assert.AreEqual(9L, SchemaFieldAccessor.GetInteger(document, plain));
        SchemaFieldAccessor.SetInteger(document, plain, 300);
        Assert.AreEqual(300L, document.Root.Get("Flags").GetInteger());
    }
}
