using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nwn.Authoring.Areas.Editing;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Resources;
using Nwn.Toolset.Avalonia.Areas;
using Nwn.Toolset.Avalonia.Areas.Properties;
using Nwn.Toolset.Avalonia.Areas.Properties.Views;
using Nwn.Toolset.Avalonia.Behaviors;
using Nwn.Toolset.Avalonia.Doors;
using Nwn.Toolset.Avalonia.Fields;
using Nwn.Toolset.Avalonia.Sounds;
using Nwn.Toolset.Avalonia.Tests.Support;
using Nwn.Toolset.Avalonia.Triggers;
using Nwn.Toolset.Avalonia.Waypoints;

namespace Nwn.Toolset.Avalonia.Tests.Areas.Properties;

[TestClass]
public sealed class AreaInstanceSelectionViewTests
{
    private const double InspectorWidth = 360;

    [TestMethod]
    public Task APlaceableFitsA360PixelColumnWithFullPrecisionBoxesAndATransformGroup()
    {
        var documents = NativeTestDocuments.CreateArea();
        var section = Seed(documents, "Placeable List", ModuleResourceType.Utp, "Placeables", Placeable(111.73f));
        section.SelectedRow = section.Rows.Single();

        return GraphTestRuntime.RunAsync(() => Host(section), window =>
        {
            try
            {
                var view = Show(window);
                var x = Form(view).FindControl<NumericUpDown>("XInput")!;
                Assert.IsTrue(x.IsEffectivelyVisible);
                Assert.IsTrue(x.Bounds.Width >= 150, $"The X box is {x.Bounds.Width}px wide; 111.730 and the spinner need more than 100.");
                Assert.AreEqual("111.730", x.FindDescendantOfType<TextBox>()!.Text);

                Assert.IsTrue(Form(view).FindControl<NumericUpDown>("FacingDegreesInput")!.IsEffectivelyVisible);
                Assert.IsFalse(Form(view).FindControl<NumericUpDown>("FacingXInput")!.IsEffectivelyVisible);

                AssertEverythingFitsTheColumn(view);

                var expander = view.FindControl<Expander>("TransformExpander")!;
                Assert.IsTrue(expander.IsVisible);
                Assert.IsFalse(expander.IsExpanded, "All values are default, so the group starts collapsed.");

                expander.IsExpanded = true;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.IsTrue(view.FindControl<NumericUpDown>("UniformScaleInput")!.IsEffectivelyVisible);
                Assert.IsFalse(view.FindControl<NumericUpDown>("ScaleXInput")!.IsEffectivelyVisible);
                view.FindControl<ToggleButton>("ScaleLockToggle")!.IsChecked = false;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.IsTrue(view.FindControl<NumericUpDown>("ScaleXInput")!.IsEffectivelyVisible);
                Assert.IsFalse(view.FindControl<NumericUpDown>("UniformScaleInput")!.IsEffectivelyVisible);
                AssertEverythingFitsTheColumn(view);

                Assert.IsTrue(view.FindControl<TextBox>("CommentInput")!.AcceptsReturn);
            }
            finally
            {
                section.Dispose();
                documents.Dispose();
            }
        });
    }

    [TestMethod]
    public Task AnEditedBoxReachesTheDocumentThroughTheView()
    {
        var documents = NativeTestDocuments.CreateArea();
        var section = Seed(documents, "Placeable List", ModuleResourceType.Utp, "Placeables", Placeable(1f));
        section.SelectedRow = section.Rows.Single();

        return GraphTestRuntime.RunAsync(() => Host(section), window =>
        {
            try
            {
                var view = Show(window);
                view.FindControl<TextBox>("CommentInput")!.Text = "keep out";
                view.FindControl<TextBox>("CommentInput")!.Focus();
                Form(view).FindControl<NumericUpDown>("FacingDegreesInput")!.Value = 180m;
                Dispatcher.UIThread.RunJobs();

                Assert.AreEqual(180.0, section.DetailFacingDegrees, 1e-4);
                Assert.AreEqual(
                    (float)Math.PI,
                    documents.Instances.Document.Root.Get("Placeable List").Elements![0].GetSingleOrNull("Bearing")!.Value,
                    1e-5f);
            }
            finally
            {
                section.Dispose();
                documents.Dispose();
            }
        });
    }

    [TestMethod]
    public async Task SelectingAPlacementTheBoxesCannotShowExactlyEditsNothing()
    {
        // Real module data: a building saved with Bearing 4.5e-38 and full float positions. The boxes
        // show 0.0 and three decimals; showing them must not write those rounded values back.
        var documents = NativeTestDocuments.CreateArea();
        var building = NativeTestDocuments.Struct(
            ("Tag", NativeTestDocuments.Text(GffFieldType.CExoString, "vault")),
            ("TemplateResRef", NativeTestDocuments.Text(GffFieldType.ResRef, "vault_tpl")),
            ("X", NativeTestDocuments.Float(73.87593078613281f)),
            ("Y", NativeTestDocuments.Float(95.9156494140625f)),
            ("Z", NativeTestDocuments.Float(5.010000228881836f)),
            ("Bearing", NativeTestDocuments.Float(4.500043568347315e-38f)));
        var section = Seed(documents, "Placeable List", ModuleResourceType.Utp, "Placeables", building);
        var historyChanges = 0;
        documents.HistoryChanged += () => historyChanges++;

        // The editor's way round: one selection view, handed the section once a row is picked.
        // Values are read inside the UI run and asserted after it, so a failure reports instead of
        // stalling the headless dispatcher.
        float? bearing = null, x = null;
        string? facingText = null;
        await GraphTestRuntime.RunAsync(() => Host(section, bindLater: true), window =>
        {
            try
            {
                var view = Show(window);
                section.SelectedRow = section.Rows.Single();
                view.DataContext = section;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var saved = documents.Instances.Document.Root.Get("Placeable List").Elements![0];
                bearing = saved.GetSingleOrNull("Bearing");
                x = saved.GetSingleOrNull("X");
                facingText = Form(view).FindControl<NumericUpDown>("FacingDegreesInput")?
                    .FindDescendantOfType<TextBox>()?.Text;
            }
            finally
            {
                section.Dispose();
                documents.Dispose();
            }
        });

        Assert.AreEqual(0, historyChanges, "Selecting a placement recorded an edit.");
        Assert.AreEqual(4.500043568347315e-38f, bearing);
        Assert.AreEqual(73.87593078613281f, x);
        Assert.AreEqual("0.0", facingText);
    }

    [TestMethod]
    public Task EveryTypedEditorSizesToItsContentAndStacksInsideA360PixelScrollViewer()
    {
        var documents = NativeTestDocuments.CreateArea();
        var editors = new AreaInstanceEditorFactory(
            "test_area",
            new DoorBehaviorEditorHost { Catalog = new FakeDoorBehaviorCatalog() },
            new WaypointBehaviorEditorHost { Catalog = new FakeWaypointBehaviorCatalog() },
            new SoundBehaviorEditorHost { Catalog = new FakeSoundBehaviorCatalog() },
            new TriggerBehaviorEditorHost { Catalog = new FakeTriggerBehaviorCatalog() });
        var sections = new[]
        {
            Seed(documents, "Door List", ModuleResourceType.Utd, "Doors", NativeTestDocuments.Placement("door_a", "door"), editors),
            Seed(documents, "WaypointList", ModuleResourceType.Utw, "Waypoints", NativeTestDocuments.Placement("wp_a", "wp"), editors),
            Seed(documents, "SoundList", ModuleResourceType.Uts, "Sounds", NativeTestDocuments.Placement("snd_a", "snd"), editors),
            Seed(documents, "TriggerList", ModuleResourceType.Utt, "Triggers", NativeTestDocuments.Placement("trg_a", "trg"), editors),
        };

        return GraphTestRuntime.RunAsync(
            () => new Border(),
            window =>
            {
                try
                {
                    foreach (var section in sections)
                    {
                        section.SelectedRow = section.Rows.Single();
                        window.Content = Host(section);
                        Dispatcher.UIThread.RunJobs();
                        window.UpdateLayout();

                        var view = window.GetVisualDescendants().OfType<AreaInstanceSelectionView>().Single();
                        var editor = view.GetVisualDescendants().OfType<UserControl>()
                            .Where(candidate => candidate.IsEffectivelyVisible &&
                                                candidate.GetType().Name.EndsWith("BehaviorEditorView", StringComparison.Ordinal))
                            .ToList();
                        Assert.AreEqual(1, editor.Count, section.Title);
                        Assert.IsTrue(double.IsNaN(editor[0].Height), $"{section.Title} editor keeps a fixed Height.");
                        Assert.AreEqual(0, editor[0].MinHeight, $"{section.Title} editor keeps a MinHeight.");
                        Assert.IsTrue(editor[0].Bounds.Height > 100, $"{section.Title} editor collapsed to {editor[0].Bounds.Height}px.");
                        Assert.IsTrue(editor[0].Bounds.Width <= InspectorWidth + 0.5, section.Title);

                        // Every tab of the editor must lay out at this width, not just the first.
                        var sawStackedRail = false;
                        foreach (var tabs in editor[0].GetVisualDescendants().OfType<TabControl>().Where(tab => tab.IsEffectivelyVisible).ToList())
                        {
                            for (var index = 0; index < tabs.ItemCount; index++)
                            {
                                tabs.SelectedIndex = index;
                                Dispatcher.UIThread.RunJobs();
                                window.UpdateLayout();
                                Assert.IsTrue(editor[0].Bounds.Width <= InspectorWidth + 0.5, $"{section.Title} tab {index} widened the editor to {editor[0].Bounds.Width}px.");
                                Assert.IsTrue(editor[0].Bounds.Height > 50, $"{section.Title} tab {index} collapsed.");
                                foreach (var panel in editor[0].GetVisualDescendants().OfType<SidebarSplitPanel>().Where(panel => panel.IsEffectivelyVisible))
                                {
                                    Assert.IsTrue(panel.IsStacked, $"{section.Title} tab {index} did not stack its sidebar at {InspectorWidth}px.");
                                    sawStackedRail = true;
                                }
                            }
                        }

                        Assert.IsTrue(sawStackedRail, $"{section.Title} editor has no sidebar split to stack.");
                        AssertEverythingFitsTheColumn(view);
                    }
                }
                finally
                {
                    foreach (var section in sections)
                        section.Dispose();
                    documents.Dispose();
                }
            });
    }

    [TestMethod]
    public Task TheWheelScrollsThePageOnlyOnceAnInstanceGridIsAtTheEndOfItsOwnRange()
    {
        var documents = NativeTestDocuments.CreateArea();
        var section = Seed(documents, "Placeable List", ModuleResourceType.Utp, "Placeables", Placeable(0f));
        for (var index = 1; index < 40; index++)
            Seed(documents, "Placeable List", ModuleResourceType.Utp, "Placeables", Placeable(index));
        section.RefreshFromDocument();
        section.IsExpanded = true;
        var page = new AreaPropertiesPageViewModel(new EditorFieldContext(documents.Area.Document, documents.ExecuteArea));
        page.Sections.Add(section);

        return GraphTestRuntime.RunAsync(
            () => new ScrollViewer
            {
                Content = new StackPanel
                {
                    Children = { new AreaPropertiesPageView { DataContext = page }, new Border { Height = 1500 } },
                },
            },
            window =>
            {
                try
                {
                    var scroll = window.GetVisualDescendants().OfType<ScrollViewer>().First();
                    var grid = window.GetVisualDescendants().OfType<DataGrid>().First();
                    var point = grid.TranslatePoint(new Point(10, 10), window)!.Value;
                    var bar = grid.GetVisualDescendants().OfType<ScrollBar>().First(candidate => candidate.Orientation == global::Avalonia.Layout.Orientation.Vertical);
                    Assert.IsTrue(bar.Maximum > 0, "Forty rows must overflow the grid.");
                    Assert.AreEqual(0d, scroll.Offset.Y);

                    window.MouseWheel(point, new Vector(0, -1));
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsTrue(bar.Value > 0, "A grid with room left keeps the wheel.");
                    Assert.AreEqual(0d, scroll.Offset.Y);

                    bar.Value = bar.Maximum;
                    Dispatcher.UIThread.RunJobs();
                    window.MouseWheel(point, new Vector(0, -1));
                    Dispatcher.UIThread.RunJobs();

                    Assert.IsTrue(scroll.Offset.Y > 0, "A grid at the end of its range must hand the wheel to the page.");
                }
                finally
                {
                    section.Dispose();
                    documents.Dispose();
                }
            });
    }

    private static Control Host(AreaInstanceSectionViewModel section, bool bindLater = false) => new Border
    {
        Width = InspectorWidth,
        HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
        Child = new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = new AreaInstanceSelectionView { DataContext = bindLater ? null : section },
        },
    };

    private static AreaInstanceSelectionView Show(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return window.GetVisualDescendants().OfType<AreaInstanceSelectionView>().Single();
    }

    private static AreaInstanceDetailForm Form(AreaInstanceSelectionView view) =>
        view.GetVisualDescendants().OfType<AreaInstanceDetailForm>().Single();

    private static void AssertEverythingFitsTheColumn(Control view)
    {
        var root = view.GetVisualRoot() as Visual ?? view;
        foreach (var box in view.GetVisualDescendants().OfType<NumericUpDown>().Where(box => box.IsEffectivelyVisible))
        {
            var origin = box.TranslatePoint(new Point(0, 0), root)!.Value;
            Assert.IsTrue(origin.X + box.Bounds.Width <= InspectorWidth + 0.5,
                $"{box.Name} ends at {origin.X + box.Bounds.Width}px, past the {InspectorWidth}px column.");
        }
    }

    private static JsonGffStruct Placeable(float x) => NativeTestDocuments.Struct(
        ("Tag", NativeTestDocuments.Text(GffFieldType.CExoString, "crate")),
        ("TemplateResRef", NativeTestDocuments.Text(GffFieldType.ResRef, "crate_tpl")),
        ("X", NativeTestDocuments.Float(x)),
        ("Y", NativeTestDocuments.Float(0f)),
        ("Z", NativeTestDocuments.Float(0f)),
        ("Bearing", NativeTestDocuments.Float(0f)));

    private static AreaInstanceSectionViewModel Seed(
        AreaDocumentEditSession documents,
        string listField,
        ModuleResourceType type,
        string title,
        JsonGffStruct instance,
        IAreaInstanceEditorFactory? editors = null)
    {
        documents.ExecuteInstances("seed", () =>
        {
            var list = documents.Instances.Document.Root.GetOrNull(listField);
            if (list == null)
            {
                list = JsonGffField.CreateList();
                documents.Instances.Document.Root.Add(listField, list);
            }

            list.InsertElement(list.Elements!.Count, instance);
            new GicDocument(documents.Comments.Document).InsertBlankComment(
                listField, type, list.Elements.Count - 1, list.Elements.Count);
        });

        return new AreaInstanceSectionViewModel(title, listField, type, new AreaInstanceSectionHost
        {
            Instances = documents.Instances,
            Comments = documents.Comments,
            RunEdit = documents.ExecuteInstances,
            Blueprints = new FakeAreaInstanceBlueprintSource(),
            Editors = editors,
        });
    }
}
