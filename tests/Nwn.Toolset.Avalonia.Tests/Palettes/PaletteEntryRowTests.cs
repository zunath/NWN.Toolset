using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Toolset.Avalonia.Palettes;

namespace Nwn.Toolset.Avalonia.Tests.Palettes;

[TestClass]
public sealed class PaletteEntryRowTests
{
    [TestMethod]
    [DataRow("(Eraser)", "E")]
    [DataRow("grass", "G")]
    [DataRow("  - 3 way crossing", "3")]
    [DataRow("---", "?")]
    [DataRow("", "?")]
    public void GlyphIsTheFirstLetterOrDigitOfTheName(string name, string expected)
    {
        var row = new PaletteEntryRow(new PaletteEntrySnapshot(new PaletteEntryId("tile/" + name), PaletteEntryKind.Tile,
            null, PaletteSource.Custom, string.Empty, name, string.Empty, Array.Empty<PaletteCategoryId>(), 1, 1,
            Array.Empty<string>(), new PaletteEntryCapabilities(true, false, false, false, null)), 1);

        Assert.AreEqual(expected, row.Glyph);
    }
}
