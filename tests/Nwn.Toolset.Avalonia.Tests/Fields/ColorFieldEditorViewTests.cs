using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Fields;
using Nwn.Toolset.Avalonia.Fields;
using Nwn.Toolset.Avalonia.Fields.Views;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Fields;

[TestClass]
public sealed class ColorFieldEditorViewTests
{
    [TestMethod]
    public Task AColourFieldDrawsASwatchWithHexTextAndAWorkingPicker()
    {
        var document = NativeTestDocuments.Create("ARE ");
        document.Root.Add("SunDiffuseColor", NativeTestDocuments.Integer(GffFieldType.Dword, 0x00C86485));
        var context = new EditorFieldContext(document, (_, mutation) => { mutation(); return true; });
        var field = (ColorFieldViewModel)FieldViewModelFactory.Create(new FieldDescriptor
        {
            Label = "Sun Diffuse Color", FieldName = "SunDiffuseColor",
            Kind = EditorKind.Color, FieldType = GffFieldType.Dword
        }, context);

        return GraphTestRuntime.RunAsync(
            () => new FieldView { DataContext = field },
            window =>
            {
                var editor = window.GetVisualDescendants().OfType<ColorFieldEditor>().Single();
                Assert.AreSame(field, editor.DataContext);
                var hex = editor.GetVisualDescendants().OfType<TextBox>().Single();
                Assert.AreEqual("#8564C8", hex.Text);

                // The picker brings its own theme, so it draws even in a host that never loaded it.
                var swatch = editor.GetVisualDescendants().OfType<Button>().Single();
                var flyout = (Flyout)swatch.Flyout!;
                flyout.ShowAt(swatch);
                Dispatcher.UIThread.RunJobs();
                var content = (Control)flyout.Content!;
                content.UpdateLayout();
                var picker = content.GetVisualDescendants().OfType<ColorView>().Single();
                Assert.IsTrue(picker.Bounds.Width > 0 && picker.Bounds.Height > 0, "the picker has a template");
                Assert.AreEqual(field.Color, picker.Color);
                flyout.Hide();
                Dispatcher.UIThread.RunJobs();
            });
    }
}
