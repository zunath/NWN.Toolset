using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Fields;
using Nwn.Toolset.Avalonia.Fields;
using Nwn.Toolset.Avalonia.Fields.Views;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Fields;

[TestClass]
public sealed class FieldViewKindsViewTests
{
    private static EditorFieldContext Context(JsonGffDocument document) =>
        new(document, (_, mutation) => { mutation(); return true; });

    [TestMethod]
    public Task ABitToggleDrawsTwoSegmentsAndAClickFlipsOnlyItsBit()
    {
        var document = NativeTestDocuments.Create("ARE ");
        document.Root.Add("Flags", NativeTestDocuments.Integer(GffFieldType.Dword, 5));
        var field = (BitToggleFieldViewModel)FieldViewModelFactory.Create(new FieldDescriptor
        {
            Label = "Elevation", FieldName = "Flags", Kind = EditorKind.BitToggle, FieldType = GffFieldType.Dword,
            BitMask = 2, OffLabel = "Above ground", OnLabel = "Underground",
        }, Context(document));

        return GraphTestRuntime.RunAsync(
            () => new FieldView { DataContext = field },
            window =>
            {
                var buttons = window.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("segment")).ToList();
                CollectionAssert.AreEqual(new object[] { "Above ground", "Underground" },
                    buttons.Select(button => button.Content).ToArray());
                Assert.IsTrue(buttons[0].Classes.Contains("selected"));
                Assert.IsFalse(buttons[1].Classes.Contains("selected"));

                buttons[1].Command!.Execute(null);

                Assert.AreEqual(7L, document.Root.Get("Flags").GetInteger());
                Assert.IsTrue(buttons[1].Classes.Contains("selected"));
                Assert.IsFalse(buttons[0].Classes.Contains("selected"));
            });
    }

    [TestMethod]
    public Task ASliderDrawsASliderAndANumberBoxOnOneValue()
    {
        var document = NativeTestDocuments.Create("ARE ");
        document.Root.Add("ChanceRain", NativeTestDocuments.Integer(GffFieldType.Int, 30));
        var field = (SliderFieldViewModel)FieldViewModelFactory.Create(new FieldDescriptor
        {
            Label = "Chance of Rain", FieldName = "ChanceRain", Kind = EditorKind.Slider, FieldType = GffFieldType.Int,
            Minimum = 0, Maximum = 100, Suffix = "%",
        }, Context(document));

        return GraphTestRuntime.RunAsync(
            () => new FieldView { DataContext = field },
            window =>
            {
                var slider = window.GetVisualDescendants().OfType<Slider>().Single();
                var box = window.GetVisualDescendants().OfType<NumericUpDown>().Single();
                Assert.AreEqual(100d, slider.Maximum);
                Assert.AreEqual(30d, slider.Value);
                Assert.AreEqual(30m, box.Value);
                Assert.IsTrue(window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "%"));

                slider.Value = 64;
                Assert.AreEqual(64L, field.Value);
                Assert.AreEqual(64m, box.Value);
                Assert.AreEqual(30L, document.Root.Get("ChanceRain").GetInteger(), "the write waits for the drag to settle");
                field.CommitPending();
                Assert.AreEqual(64L, document.Root.Get("ChanceRain").GetInteger());
            });
    }

    [TestMethod]
    public Task ReadOnlyTextAndIntegersArePlainTextNotDisabledBoxes()
    {
        var document = NativeTestDocuments.Create("ARE ");
        document.Root.Add("ResRef", NativeTestDocuments.Text(GffFieldType.ResRef, "area_one"));
        document.Root.Add("Width", NativeTestDocuments.Integer(GffFieldType.Int, 12));
        var text = FieldViewModelFactory.Create(new FieldDescriptor
        {
            Label = "ResRef", FieldName = "ResRef", Kind = EditorKind.Text, FieldType = GffFieldType.ResRef, IsReadOnly = true,
        }, Context(document));
        var number = FieldViewModelFactory.Create(new FieldDescriptor
        {
            Label = "Width", FieldName = "Width", Kind = EditorKind.Integer, FieldType = GffFieldType.Int, IsReadOnly = true,
        }, Context(document));

        return GraphTestRuntime.RunAsync(
            () => new StackPanel { Children = { new FieldView { DataContext = text }, new FieldView { DataContext = number } } },
            window =>
            {
                var visibleText = window.GetVisualDescendants().OfType<SelectableTextBlock>()
                    .Where(block => block.IsEffectivelyVisible).Select(block => block.Text).ToArray();
                CollectionAssert.AreEquivalent(new[] { "area_one", "12" }, visibleText);
                Assert.IsFalse(window.GetVisualDescendants().OfType<TextBox>().Any(box => box.IsEffectivelyVisible));
                Assert.IsFalse(window.GetVisualDescendants().OfType<NumericUpDown>().Any(box => box.IsEffectivelyVisible));
            });
    }

    [TestMethod]
    public Task AMultilineTextFieldDrawsATallWrappingBox()
    {
        var document = NativeTestDocuments.Create("ARE ");
        var field = FieldViewModelFactory.Create(new FieldDescriptor
        {
            Label = "Comments", FieldName = "Comments", Kind = EditorKind.Text, FieldType = GffFieldType.CExoString,
            IsMultiline = true,
        }, Context(document));

        return GraphTestRuntime.RunAsync(
            () => new FieldView { DataContext = field },
            window =>
            {
                var box = window.GetVisualDescendants().OfType<TextBox>().Single(candidate => candidate.IsEffectivelyVisible);
                Assert.IsTrue(box.AcceptsReturn);
                Assert.IsTrue(box.MinHeight >= 80);
            });
    }

    [TestMethod]
    public Task NumberBoxesAreWideEnoughForSevenSignedDigitsWithDecimals()
    {
        var document = NativeTestDocuments.Create("ARE ");
        var field = FieldViewModelFactory.Create(new FieldDescriptor
        {
            Label = "Fog", FieldName = "FogClipDist", Kind = EditorKind.Float, FieldType = GffFieldType.Float,
        }, Context(document));

        return GraphTestRuntime.RunAsync(
            () => new FieldView { DataContext = field },
            window =>
            {
                var box = window.GetVisualDescendants().OfType<NumericUpDown>().Single();
                Assert.IsTrue(box.MinWidth >= 160);
                Assert.AreEqual("0.####", box.FormatString);
            });
    }
}
