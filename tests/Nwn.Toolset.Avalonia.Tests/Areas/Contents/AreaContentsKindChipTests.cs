using System.Numerics;
using Nwn.Authoring.Resources;
using Nwn.Toolset.Avalonia.Areas.Contents;

namespace Nwn.Toolset.Avalonia.Tests.Areas.Contents;

[TestClass]
public sealed class AreaContentsKindChipTests
{
    [TestMethod]
    public void ChipsListAllThenEveryKindWithObjects()
    {
        var model = new AreaContentsViewModel();
        model.SetContents(Snapshot(), new Actions());

        CollectionAssert.AreEqual(
            new ModuleResourceType?[] { null, ModuleResourceType.Utc, ModuleResourceType.Utp },
            model.KindChips.Select(chip => chip.ResourceType).ToArray(),
            "The empty Doors section gets no chip.");
        Assert.IsTrue(model.KindChips[0].IsSelected);
    }

    [TestMethod]
    public void KindChipsFilterRowsAndCombineWithSearch()
    {
        var model = new AreaContentsViewModel();
        model.SetContents(Snapshot(), new Actions());
        Assert.AreEqual(3, KindRows(model).Count(), "Doors still shows as an empty kind with no filter.");

        model.ToggleKindFilterCommand.Execute(model.KindChips[2]);
        CollectionAssert.AreEqual(new[] { ModuleResourceType.Utp }, KindRows(model).ToArray());
        Assert.IsFalse(model.KindChips[0].IsSelected);
        Assert.IsTrue(model.KindChips[2].IsSelected);

        model.ToggleKindFilterCommand.Execute(model.KindChips[1]);
        CollectionAssert.AreEquivalent(
            new[] { ModuleResourceType.Utc, ModuleResourceType.Utp }, KindRows(model).ToArray());

        model.Filter = "womp";
        var utc = model.Rows.Single(row => row.Kind == AreaContentsNodeKind.Kind && row.ResourceType == ModuleResourceType.Utc);
        var utp = model.Rows.Single(row => row.Kind == AreaContentsNodeKind.Kind && row.ResourceType == ModuleResourceType.Utp);
        Assert.AreEqual(1, utc.Children.Count);
        Assert.AreEqual(0, utp.Children.Count, "Search narrows within the selected kinds.");

        model.ToggleKindFilterCommand.Execute(model.KindChips[2]);
        model.ToggleKindFilterCommand.Execute(model.KindChips[1]);
        Assert.IsTrue(model.KindChips[0].IsSelected, "No kind chip selected means All.");
        model.ToggleKindFilterCommand.Execute(model.KindChips[1]);
        model.ShowAllKindsCommand.Execute(null);
        Assert.AreEqual(3, KindRows(model).Count());
    }

    [TestMethod]
    public void RevealClearsAKindFilterThatExcludesTheObject()
    {
        var model = new AreaContentsViewModel();
        model.SetContents(Snapshot(), new Actions());
        model.ToggleKindFilterCommand.Execute(model.KindChips[2]);

        model.Reveal(new AreaContentsIdentity(ModuleResourceType.Utc, 0));

        Assert.AreEqual(ModuleResourceType.Utc, model.SelectedRow?.ResourceType);
    }

    [TestMethod]
    public void EyeTogglesReportToTheHostAndAreRemembered()
    {
        var actions = new Actions();
        var model = new AreaContentsViewModel();
        var raised = new List<(ModuleResourceType, bool)>();
        model.KindHiddenChanged += (type, hidden) => raised.Add((type, hidden));
        model.SetContents(Snapshot(), actions);
        var chip = model.KindChips[1];

        model.ToggleKindHiddenCommand.Execute(chip);

        CollectionAssert.AreEqual(new[] { (ModuleResourceType.Utc, true) }, actions.Visibility);
        CollectionAssert.AreEqual(new[] { (ModuleResourceType.Utc, true) }, raised);
        Assert.IsTrue(chip.IsHidden);
        Assert.IsTrue(model.HiddenKinds.Contains(ModuleResourceType.Utc));
        Assert.IsTrue(model.Rows.Any(row => row.ResourceType == ModuleResourceType.Utc), "Hiding in the map keeps the rows.");

        model.SetContents(Snapshot(), actions);
        Assert.IsTrue(model.KindChips[1].IsHidden, "The choice survives a snapshot refresh.");

        model.SetKindHidden(ModuleResourceType.Utc, true);
        Assert.AreEqual(1, actions.Visibility.Count, "Setting the same state again does nothing.");
        model.ToggleKindHiddenCommand.Execute(model.KindChips[1]);
        Assert.IsFalse(model.HiddenKinds.Contains(ModuleResourceType.Utc));
    }

    [TestMethod]
    public void RowActionsGoThroughTheHostAndDuplicateNeedsTheEditInterface()
    {
        var actions = new Actions();
        var model = new AreaContentsViewModel();
        model.SetContents(Snapshot(), actions);
        model.ToggleKindFilterCommand.Execute(model.KindChips[1]);
        model.SelectedRow = model.Rows.First(row => row.Kind == AreaContentsNodeKind.Instance);

        model.FocusSelectedCommand.Execute(null);
        model.DuplicateSelectedCommand.Execute(null);

        var selected = model.SelectedRow!.Identities.Single();
        Assert.AreEqual(selected, actions.Framed);
        Assert.AreEqual(selected, actions.Duplicated!.Single());
        Assert.IsTrue(model.CanDuplicate);

        model.SetContents(Snapshot(), new BasicActions());
        Assert.IsFalse(model.CanDuplicate);
    }

    private static IEnumerable<ModuleResourceType> KindRows(AreaContentsViewModel model) =>
        model.Rows.Where(row => row.Kind == AreaContentsNodeKind.Kind).Select(row => row.ResourceType);

    private static AreaContentsSnapshot Snapshot() => new("chips", new[]
    {
        new AreaContentsSection(ModuleResourceType.Utc, "Creatures", new[]
        {
            new AreaContentsEntry(ModuleResourceType.Utc, 0, "Womp rat", "womprat", "rat_a", Vector3.Zero),
            new AreaContentsEntry(ModuleResourceType.Utc, 1, "Trader", "trader", "trader_a", Vector3.One)
        }),
        new AreaContentsSection(ModuleResourceType.Utd, "Doors", Array.Empty<AreaContentsEntry>()),
        new AreaContentsSection(ModuleResourceType.Utp, "Placeables", new[]
        {
            new AreaContentsEntry(ModuleResourceType.Utp, 0, "Crate", "crate", "crate_a", Vector3.Zero)
        })
    });

    private class BasicActions : IAreaContentsActions
    {
        public AreaContentsIdentity? Framed { get; private set; }
        public void Select(AreaContentsIdentity identity) { }
        public void Frame(AreaContentsIdentity identity) => Framed = identity;
        public void OpenProperties(AreaContentsIdentity identity) { }
        public Task<bool> DeleteAsync(IReadOnlyList<AreaContentsIdentity> identities, string displayName, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class Actions : BasicActions, IAreaContentsVisibilityActions, IAreaContentsEditActions
    {
        public List<(ModuleResourceType, bool)> Visibility { get; } = new();
        public IReadOnlyList<AreaContentsIdentity>? Duplicated { get; private set; }
        public void SetKindHidden(ModuleResourceType resourceType, bool hidden) => Visibility.Add((resourceType, hidden));
        public bool Duplicate(IReadOnlyList<AreaContentsIdentity> identities)
        {
            Duplicated = identities;
            return true;
        }
    }
}
