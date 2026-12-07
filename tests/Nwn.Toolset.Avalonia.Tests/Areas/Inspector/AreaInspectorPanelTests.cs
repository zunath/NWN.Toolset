using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nwn.Toolset.Avalonia.Areas.Inspector;
using Nwn.Toolset.Avalonia.Areas.Properties;
using Nwn.Toolset.Avalonia.Fields;
using Nwn.Toolset.Avalonia.Fields.Views;
using Nwn.Toolset.Avalonia.Localization;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Areas.Inspector;

[TestClass]
public sealed class AreaInspectorPanelTests
{
    [TestMethod]
    public void TheEnglishCatalogCoversEveryId()
    {
        foreach (var id in Enum.GetValues<AreaInspectorStringId>())
            Assert.IsFalse(string.IsNullOrWhiteSpace(AreaInspectorTexts.English.Get(id)), id.ToString());
        Assert.ThrowsExactly<ArgumentException>(() => new AreaInspectorTexts(new Dictionary<AreaInspectorStringId, string>()));
    }

    [TestMethod]
    public Task EachTabShowsItsContentOrItsEmptyLine()
    {
        return GraphTestRuntime.RunAsync(
            () => new AreaInspectorPanel
            {
                SelectionContent = new TextBlock { Text = "selected door" },
                AreaContent = new TextBlock { Text = "area settings" },
                Width = 400,
            },
            window =>
            {
                var panel = (AreaInspectorPanel)window.Content!;
                var selection = (TextBlock)panel.SelectionContent!;
                var area = (TextBlock)panel.AreaContent!;
                Assert.AreEqual(AreaInspectorTab.Area, panel.SelectedTab, "The Area tab is the default.");
                Assert.IsTrue(Shown(area));
                Assert.IsFalse(Shown(selection));

                panel.SelectedTab = AreaInspectorTab.Selection;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(Shown(selection));
                Assert.IsFalse(Shown(area));

                panel.SelectedTab = AreaInspectorTab.Tile;
                Dispatcher.UIThread.RunJobs();
                var empty = panel.GetVisualDescendants().OfType<TextBlock>()
                    .Single(text => text.IsEffectivelyVisible && text.Classes.Contains("inspector-empty"));
                Assert.AreEqual(AreaInspectorTexts.English.Get(AreaInspectorStringId.NoTile), empty.Text);

                panel.SelectionContent = null;
                panel.SelectedTab = AreaInspectorTab.Selection;
                Dispatcher.UIThread.RunJobs();
                empty = panel.GetVisualDescendants().OfType<TextBlock>()
                    .Single(text => text.IsEffectivelyVisible && text.Classes.Contains("inspector-empty"));
                Assert.AreEqual(AreaInspectorTexts.English.Get(AreaInspectorStringId.NoSelection), empty.Text);
            });
    }

    [TestMethod]
    public Task ClickingATabSelectsItAndClickingItAgainKeepsItSelected()
    {
        return GraphTestRuntime.RunAsync(
            () => new AreaInspectorPanel { Width = 400 },
            window =>
            {
                var panel = (AreaInspectorPanel)window.Content!;
                var tabs = panel.GetVisualDescendants().OfType<ToggleButton>().ToList();
                Assert.AreEqual(3, tabs.Count);
                var selectionTab = tabs.Single(tab => Equals(tab.Content, "Selection"));

                selectionTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.AreEqual(AreaInspectorTab.Selection, panel.SelectedTab);
                Assert.IsTrue(selectionTab.IsChecked);

                selectionTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.AreEqual(AreaInspectorTab.Selection, panel.SelectedTab);
                Assert.IsTrue(selectionTab.IsChecked, "A second click must not leave no tab chosen.");

                panel.ShowTileTab = false;
                panel.SelectedTab = AreaInspectorTab.Tile;
                Dispatcher.UIThread.RunJobs();
                Assert.IsFalse(tabs.Single(tab => Equals(tab.Content, "Tile")).IsVisible);
                Assert.IsTrue(tabs.Single(tab => Equals(tab.Content, "Area")).IsChecked,
                    "A host with no tiles falls back to the Area tab.");
            });
    }

    [TestMethod]
    public Task TheAreaTabDrawsOneFoldableCardPerSettingsGroup()
    {
        var documents = NativeTestDocuments.CreateArea();
        var page = new AreaPropertiesPageViewModel(new EditorFieldContext(documents.Area.Document, documents.ExecuteArea));
        Assert.AreEqual(page.AreaPropertyGroups.Count, page.Cards.Count);
        Assert.IsNotNull(page.CardFor("Lighting"));

        return GraphTestRuntime.RunAsync(
            () => new AreaInspectorPanel { AreaContent = new AreaSettingsView { DataContext = page }, Width = 400 },
            window =>
            {
                var view = window.GetVisualDescendants().OfType<AreaSettingsView>().Single();
                var cards = view.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("card")).ToList();
                Assert.AreEqual(page.Cards.Count, cards.Count);
                var visibleFields = view.GetVisualDescendants().OfType<FieldView>().Count(field => field.IsEffectivelyVisible);
                Assert.AreEqual(page.AreaPropertyGroups.Sum(group => group.Fields.Count), visibleFields);

                var lighting = page.CardFor("Lighting")!;
                lighting.ToggleCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Assert.AreEqual(visibleFields - lighting.Group.Fields.Count,
                    view.GetVisualDescendants().OfType<FieldView>().Count(field => field.IsEffectivelyVisible));

                page.CollapseAllCards();
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(0, view.GetVisualDescendants().OfType<FieldView>().Count(field => field.IsEffectivelyVisible));
                page.ExpandAllCards();
                Assert.IsTrue(page.Cards.All(card => card.IsExpanded));

                lighting.Extra = new CheckBox { Content = "Show the night colours" };
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(view.GetVisualDescendants().OfType<CheckBox>()
                    .Any(box => Equals(box.Content, "Show the night colours") && box.IsEffectivelyVisible));
            });
    }

    // The theme's scroll gutter is left out of the presenter's measure but taken from its arrange:
    // the cards were measured at the viewport's width, laid out 16 px narrower and clipped.
    [TestMethod]
    public Task EveryCardFitsBesideTheScrollBarAtTheDefaultWidth()
    {
        var documents = NativeTestDocuments.CreateArea();
        var page = new AreaPropertiesPageViewModel(new EditorFieldContext(documents.Area.Document, documents.ExecuteArea));

        return GraphTestRuntime.RunAsync(
            () => new AreaInspectorPanel { AreaContent = new AreaSettingsView { DataContext = page }, Width = 380 },
            window =>
            {
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var view = window.GetVisualDescendants().OfType<AreaSettingsView>().Single();
                var scroll = window.GetVisualDescendants().OfType<ScrollViewer>().Single(viewer => viewer.Name == "ContentScroll");
                Assert.IsTrue(scroll.Viewport.Height < scroll.Extent.Height, "the cards are taller than the panel, so the bar shows");
                Assert.AreEqual(scroll.Viewport.Width - 24, view.Bounds.Width, 0.5, "the settings fill the viewport less the content margin");
                foreach (var card in view.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("card")))
                {
                    var right = card.TranslatePoint(new Point(card.Bounds.Width, 0), view)!.Value.X;
                    Assert.IsTrue(right <= view.Bounds.Width + 0.5,
                        $"a card ends at {right:0}, past the settings view's {view.Bounds.Width:0}, so its right edge is clipped");
                }
            });
    }

    // A presenter that is hidden may never attach its child, which then reports itself visible.
    private static bool Shown(Control control) => control.IsEffectivelyVisible && control.GetVisualRoot() != null;
}
