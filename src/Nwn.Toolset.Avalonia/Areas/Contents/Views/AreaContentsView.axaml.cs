using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Nwn.Toolset.Avalonia.Areas.Contents.Views;

/// <summary>Tree view for host-provided placed-instance snapshots.</summary>
public sealed partial class AreaContentsView : UserControl
{
    public static readonly StyledProperty<AreaContentsViewModel?> ContentsProperty =
        AvaloniaProperty.Register<AreaContentsView, AreaContentsViewModel?>(nameof(Contents));

    private AreaContentsNodeViewModel? _contextRow;
    private AreaContentsViewModel? _model;
    private bool _isRevealSubscribed;

    public AreaContentsViewModel? Contents
    {
        get => GetValue(ContentsProperty);
        set => SetValue(ContentsProperty, value);
    }

    public AreaContentsView() => InitializeComponent();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentsProperty)
            SetModel(change.GetNewValue<AreaContentsViewModel?>());
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        SetModel(Contents);
        SubscribeToReveal();
        QueuePendingRowReveal();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        UnsubscribeFromReveal();
        base.OnDetachedFromVisualTree(e);
    }

    private void SetModel(AreaContentsViewModel? next)
    {
        if (ReferenceEquals(next, _model))
            return;
        UnsubscribeFromReveal();
        _model = next;
        DataContext = next;
        if (_model is not null && VisualRoot is not null)
        {
            SubscribeToReveal();
            QueuePendingRowReveal();
        }
    }

    private void SubscribeToReveal()
    {
        if (_isRevealSubscribed || _model is null)
            return;
        _model.RowRevealRequested += QueuePendingRowReveal;
        _isRevealSubscribed = true;
    }

    private void UnsubscribeFromReveal()
    {
        if (!_isRevealSubscribed || _model is null)
            return;
        _model.RowRevealRequested -= QueuePendingRowReveal;
        _isRevealSubscribed = false;
    }

    private void QueuePendingRowReveal() => Dispatcher.UIThread.Post(() =>
    {
        if (VisualRoot is not null && _model?.TryTakePendingRowReveal(out var row) == true)
            RowsList.ScrollIntoView(row);
    }, DispatcherPriority.Render);

    private void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed &&
            sender is Control { DataContext: AreaContentsNodeViewModel row })
            _model!.SelectedRow = row;
    }

    private void OnRowContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (sender is not Control
            { DataContext: AreaContentsNodeViewModel { CanOpenProperties: true } row } owner || _model is null)
        {
            _contextRow = null;
            e.Handled = true;
            return;
        }

        _contextRow = row;
        _model.SelectedRow = row;
        if (row.Kind == AreaContentsNodeKind.Instance && _model.CreateSelectionMenu?.Invoke() is { } selectionMenu)
        {
            _contextRow = null;
            selectionMenu.Open(owner);
            e.Handled = true;
            return;
        }

        if (owner.ContextMenu is { } menu && !menu.IsOpen)
        {
            ConfigureRowMenu(menu, row);
            menu.Open(owner);
        }
        e.Handled = true;
    }

    // Texts and availability are set per open rather than bound: the menu lives in a data template and
    // is not in the visual tree, so it cannot reach the view model through a binding.
    private void ConfigureRowMenu(ContextMenu menu, AreaContentsNodeViewModel row)
    {
        var texts = _model!.RowMenuTexts;
        foreach (var item in menu.Items.OfType<MenuItem>())
        {
            switch (item.Tag as string)
            {
                case "focus":
                    item.Header = texts.Focus;
                    item.IsVisible = row.Kind == AreaContentsNodeKind.Instance;
                    break;
                case "duplicate":
                    item.Header = texts.Duplicate;
                    item.IsVisible = _model.CanDuplicate && row.IsDeletable;
                    break;
                case "delete":
                    item.Header = texts.Delete;
                    item.IsVisible = row.IsDeletable;
                    item.InputGesture = new KeyGesture(Key.Delete);
                    break;
            }
        }
    }

    private void OnFocusClick(object? sender, RoutedEventArgs e) => _model?.FocusSelectedCommand.Execute(null);

    private void OnDuplicateClick(object? sender, RoutedEventArgs e) => _model?.DuplicateSelectedCommand.Execute(null);

    private void OnDeleteClick(object? sender, RoutedEventArgs e) => _model?.DeleteSelectedCommand.Execute(null);

    private void OnOpenPropertiesClick(object? sender, RoutedEventArgs e)
    {
        if (_contextRow is not null)
            _model?.OpenPropertiesCommand.Execute(_contextRow);
        _contextRow = null;
    }

    private void OnRowDoubleTapped(object? sender, TappedEventArgs e) =>
        _model?.OpenCommand.Execute(_model.SelectedRow);

    private void OnRowKeyDown(object? sender, KeyEventArgs e)
    {
        if (_model is null)
            return;
        if (e.Key == Key.Delete)
        {
            _model.DeleteSelectedCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            _model.OpenCommand.Execute(_model.SelectedRow);
            e.Handled = true;
        }
    }
}
