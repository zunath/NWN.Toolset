// SPDX-License-Identifier: MIT

using System.ComponentModel;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Nwn.Toolset.Avalonia.Areas;
using Nwn.Toolset.Avalonia.Localization;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Areas;

[TestClass]
public sealed class AreaSelectionEditMenuTests
{
    [TestMethod]
    public async Task EditItemsAppearOnlyWhenTheStateImplementsTheEditInterface()
    {
        var plainCount = 0;
        await GraphTestRuntime.RunAsync(() => new Button { ContextMenu = new AreaSelectionContextMenu(new PlainState()) },
            window => plainCount = ((Button)window.Content!).ContextMenu!.Items.Count);
        Assert.AreEqual(6, plainCount, "A host without the edit interface keeps header, kind, separator and three actions.");

        var state = new EditState();
        await GraphTestRuntime.RunAsync(() => new Button { ContextMenu = new AreaSelectionContextMenu(state) }, window =>
        {
            var host = (Button)window.Content!;
            var menu = (AreaSelectionContextMenu)host.ContextMenu!;
            menu.Open(host);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var items = menu.Items.OfType<MenuItem>().ToArray();
            string Header(AreaSelectionStringId id) => AreaSelectionTexts.English.Get(id);
            MenuItem Find(AreaSelectionStringId id) => items.Single(item => (string?)item.Header == Header(id));

            Assert.IsTrue(menu.Items.Count > plainCount);
            Assert.AreEqual(new KeyGesture(Key.Delete), Find(AreaSelectionStringId.Delete).InputGesture);
            Assert.AreEqual(new KeyGesture(Key.X, KeyModifiers.Control), Find(AreaSelectionStringId.Cut).InputGesture);
            Assert.AreEqual(new KeyGesture(Key.C, KeyModifiers.Control), Find(AreaSelectionStringId.Copy).InputGesture);
            Assert.AreEqual(new KeyGesture(Key.V, KeyModifiers.Control), Find(AreaSelectionStringId.Paste).InputGesture);
            Assert.AreEqual(new KeyGesture(Key.D, KeyModifiers.Control), Find(AreaSelectionStringId.Duplicate).InputGesture);
            Assert.AreEqual(new KeyGesture(Key.Space), Find(AreaSelectionStringId.DropToGround).InputGesture);
            Assert.AreEqual(new KeyGesture(Key.F), Find(AreaSelectionStringId.FocusCamera).InputGesture);
            Assert.AreSame(state.DuplicateCommand, Find(AreaSelectionStringId.Duplicate).Command);
            Assert.AreEqual(
                Header(AreaSelectionStringId.DeleteTooltip),
                ToolTip.GetTip(Find(AreaSelectionStringId.Delete)));
            Assert.IsTrue(Find(AreaSelectionStringId.Delete).IsEnabled);
            Assert.IsFalse(Find(AreaSelectionStringId.Paste).IsEnabled);

            state.CanPaste = true;
            state.Raise(nameof(IAreaSelectionEditState.CanPaste));
            Dispatcher.UIThread.RunJobs();
            Assert.IsTrue(Find(AreaSelectionStringId.Paste).IsEnabled);
            Assert.IsNull(Find(AreaSelectionStringId.CreateBlueprint).InputGesture);
        });
    }

    private class PlainState : IAreaSelectionContextMenuState
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public string SelectionName => "Thing";
        public string SelectionGlyph => "P";
        public string SelectionKindLabel => "Placeable";
        public string SelectionResRef => "thing";
        public bool CanOpenProperties => true;
        public bool CanEditBlueprint => true;
        public bool CanEditCopy => true;
        public ICommand OpenPropertiesCommand { get; } = new Cmd();
        public ICommand EditBlueprintCommand { get; } = new Cmd();
        public ICommand EditCopyCommand { get; } = new Cmd();
        public void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private sealed class EditState : PlainState, IAreaSelectionEditState
    {
        public bool CanCut => true;
        public bool CanCopy => true;
        public bool CanPaste { get; set; }
        public bool CanDuplicate => true;
        public bool CanDelete => true;
        public bool CanDropToGround => true;
        public bool CanFocusCamera => true;
        public bool CanCreateBlueprint => true;
        public bool CanUpdateFromBlueprint => true;
        public bool CanSelectAllOfBlueprint => true;
        public ICommand CutCommand { get; } = new Cmd();
        public ICommand CopyCommand { get; } = new Cmd();
        public ICommand PasteCommand { get; } = new Cmd();
        public ICommand DuplicateCommand { get; } = new Cmd();
        public ICommand DeleteCommand { get; } = new Cmd();
        public ICommand DropToGroundCommand { get; } = new Cmd();
        public ICommand FocusCameraCommand { get; } = new Cmd();
        public ICommand CreateBlueprintCommand { get; } = new Cmd();
        public ICommand UpdateFromBlueprintCommand { get; } = new Cmd();
        public ICommand SelectAllOfBlueprintCommand { get; } = new Cmd();
    }

    private sealed class Cmd : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { }
    }
}
