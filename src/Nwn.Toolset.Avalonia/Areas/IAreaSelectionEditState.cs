// SPDX-License-Identifier: MIT

using System.ComponentModel;
using System.Windows.Input;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>
/// Edit commands for the shared scene context menu, beyond what <see cref="IAreaSelectionContextMenuState"/>
/// offers. A host adds it to the state object it already passes to <see cref="AreaSelectionContextMenu"/>;
/// the menu shows these items only when the state implements it, so hosts written before it keep their menu.
/// </summary>
/// <remarks>
/// The menu only displays the keyboard shortcuts (Delete, Ctrl+X, Ctrl+C, Ctrl+V, Ctrl+D, Space, F); the
/// host binds the keys itself, as it does for the shortcuts it already has.
/// </remarks>
public interface IAreaSelectionEditState : INotifyPropertyChanged
{
    bool CanCut { get; }
    bool CanCopy { get; }
    bool CanPaste { get; }
    bool CanDuplicate { get; }
    bool CanDelete { get; }
    bool CanDropToGround { get; }
    bool CanFocusCamera { get; }

    /// <summary>Build a new blueprint from the selected instance (see <c>InstanceBlueprintBuilder</c>).</summary>
    bool CanCreateBlueprint { get; }

    /// <summary>Re-apply the selected instance's blueprint to it (see <c>AreaBlueprintUpdater</c>).</summary>
    bool CanUpdateFromBlueprint { get; }

    /// <summary>Select every instance placed from the selection's blueprint (see <c>AreaInstanceTemplateQuery</c>).</summary>
    bool CanSelectAllOfBlueprint { get; }

    ICommand CutCommand { get; }
    ICommand CopyCommand { get; }
    ICommand PasteCommand { get; }
    ICommand DuplicateCommand { get; }
    ICommand DeleteCommand { get; }
    ICommand DropToGroundCommand { get; }
    ICommand FocusCameraCommand { get; }
    ICommand CreateBlueprintCommand { get; }
    ICommand UpdateFromBlueprintCommand { get; }
    ICommand SelectAllOfBlueprintCommand { get; }
}
