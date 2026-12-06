using Avalonia.Controls;
using Avalonia;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Authoring.Resources;
using Nwn.Toolset.Avalonia.Explorer;
using Nwn.Toolset.Avalonia.Explorer.Views;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Explorer;

[TestClass]
public sealed class ModuleExplorerViewTests
{
    [TestMethod]
    public Task TheViewShowsTabsRowsAndLocalizedMenus()
    {
        var fixture = new ModuleExplorerFixture();
        fixture.Content.Add(ModuleResourceType.Nss, "one");
        fixture.SeededSection(ModuleResourceType.Nss).AddFolder("Folder");
        var controller = fixture.Open(ModuleResourceType.Nss);

        return GraphTestRuntime.RunAsync(
            () => new ModuleExplorerView { DataContext = controller },
            window =>
            {
                try
                {
                    var view = window.GetVisualDescendants().OfType<ModuleExplorerView>().Single();
                    var tree = view.FindControl<ListBox>("ModuleTree");
                    Assert.IsNotNull(tree);
                    Assert.AreEqual(2, tree.ItemCount);

                    var tabLabels = view.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToList();
                    CollectionAssert.Contains(tabLabels, "Scripts");
                    CollectionAssert.Contains(tabLabels, "Folder");
                    CollectionAssert.Contains(tabLabels, "Unsorted");

                    Assert.IsTrue(view.GetVisualDescendants().OfType<TextBox>()
                        .Any(box => box.Watermark == "Search contents..."));

                    var newButton = view.GetVisualDescendants().OfType<Button>()
                        .Single(button => Equals(button.Content, "New Script..."));
                    Assert.IsTrue(newButton.IsVisible);

                    var folderRow = view.GetVisualDescendants().OfType<Grid>()
                        .Single(grid => grid.DataContext is ExplorerNodeViewModel { Name: "Folder" } && grid.ContextMenu != null);
                    Assert.IsNotNull(folderRow.ContextMenu);
                }
                finally
                {
                    fixture.Dispose();
                }
            });
    }
    [TestMethod]
    public Task ALongResourceNameTrimsInsteadOfOverlappingItsResRef()
    {
        var fixture = new ModuleExplorerFixture();
        fixture.Content.Add(ModuleResourceType.Area, "dan_centcolony",
            "Dantooine - Central Colony Outer Courtyard and Market District");
        var controller = fixture.Open(ModuleResourceType.Area);

        return GraphTestRuntime.RunAsync(
            () =>
            {
                foreach (var branch in controller.Rows.Where(row => row.IsBranch && !row.IsExpanded).ToList())
                    controller.ToggleCommand.Execute(branch);
                return new ModuleExplorerView { Width = 300, DataContext = controller };
            },
            window =>
            {
                try
                {
                    var view = window.GetVisualDescendants().OfType<ModuleExplorerView>().Single();
                    var row = view.GetVisualDescendants().OfType<Grid>()
                        .FirstOrDefault(grid => grid.DataContext is ExplorerNodeViewModel { ResRef: "dan_centcolony" }
                                       && grid.ContextMenu != null);
                    Assert.IsNotNull(row, "Rows: " + string.Join(", ", controller.Rows.Select(r => $"{r.Name}/{r.ResRef}/{r.IsExpanded}")));
                    var texts = row.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsVisible).ToList();
                    var dump = string.Join(" | ", texts.Select(text => text.Text));
                    var name = texts.FirstOrDefault(text => text.Text?.StartsWith("Central Colony", StringComparison.Ordinal) == true);
                    var resRef = texts.FirstOrDefault(text => text.Text == "dan_centcolony");
                    Assert.IsNotNull(name, dump);
                    Assert.IsNotNull(resRef, dump);
                    var nameRight = name.TranslatePoint(new global::Avalonia.Point(name.Bounds.Width, 0), row)!.Value.X;
                    var resRefLeft = resRef.TranslatePoint(new global::Avalonia.Point(0, 0), row)!.Value.X;

                    Assert.IsTrue(nameRight <= resRefLeft + 0.5,
                        $"The name ends at {nameRight:0.0} but the resref starts at {resRefLeft:0.0}.");
                    Assert.AreEqual(global::Avalonia.Media.TextTrimming.CharacterEllipsis, name.TextTrimming);
                }
                finally
                {
                    fixture.Dispose();
                }
            });
    }
}
