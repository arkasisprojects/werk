using System;
using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Responsive two-pane container that shows master and detail side by side above <see cref="ExpandedBreakpoint"/> and collapses to a single active pane driven by <see cref="HasSelection"/> on narrower screens.
/// Keeps both panes mounted without reparenting to preserve scroll position and input state.
/// </summary>
public sealed partial class WkMasterDetailLayout : ContentView
{
    private const double DefaultMasterWidth = 320.0;

    private readonly ColumnDefinition _masterCol = new(new GridLength(DefaultMasterWidth));
    private readonly ColumnDefinition _dividerCol = new(GridLength.Auto);
    private readonly ColumnDefinition _detailCol = new(GridLength.Star);
    private readonly ContentView _masterHost = new();
    private readonly WkDivider _divider = new() { Orientation = WkDividerOrientation.Vertical };
    private readonly ContentView _detailHost = new();
    private readonly ContentView _emptyDetailHost = new() { IsVisible = false };
    private readonly Grid _detailSlot;

    /// <summary>
    /// Initializes a new instance of <see cref="WkMasterDetailLayout"/>.
    /// </summary>
    public WkMasterDetailLayout()
    {
        _detailSlot = new Grid { Children = { _detailHost, _emptyDetailHost } };
        Grid root = new()
        {
            ColumnDefinitions = { _masterCol, _dividerCol, _detailCol },
            ColumnSpacing = 0.0,
        };
        Grid.SetColumn(_masterHost, 0);
        Grid.SetColumn(_divider, 1);
        Grid.SetColumn(_detailSlot, 2);
        root.Children.Add(_masterHost);
        root.Children.Add(_divider);
        root.Children.Add(_detailSlot);

        Content = root;
        SizeChanged += OnLayoutSizeChanged;
        ApplyLayoutState();
    }

    /// <summary>
    /// Occurs when the layout transitions between single-pane and two-pane modes.
    /// </summary>
    /// <remarks>The event argument is <see langword="true"/> in two-pane mode and <see langword="false"/> in single-pane mode.</remarks>
    public event EventHandler<bool>? LayoutModeChanged;

    /// <summary>
    /// Gets or sets the view hosted in the master pane.
    /// </summary>
    [BindableProperty]
    public partial View? MasterContent { get; set; }

    /// <summary>
    /// Gets or sets the view hosted in the detail pane when <see cref="HasSelection"/> is <see langword="true"/> or when <see cref="EmptyDetailContent"/> is <see langword="null"/>.
    /// </summary>
    [BindableProperty]
    public partial View? DetailContent { get; set; }

    /// <summary>
    /// Gets or sets the placeholder view shown in the detail slot when <see cref="HasSelection"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial View? EmptyDetailContent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether an item is currently selected.
    /// </summary>
    /// <remarks>
    /// In single-pane mode, displays the detail pane when <see langword="true"/> and the master pane when <see langword="false"/>.
    /// In two-pane mode, selects between <see cref="DetailContent"/> and <see cref="EmptyDetailContent"/>.
    /// Uses <see cref="BindingMode.TwoWay"/> by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool HasSelection { get; set; }

    /// <summary>
    /// Gets or sets the width of the master pane in two-pane mode, in device-independent units. Defaults to <c>320.0</c>.
    /// </summary>
    /// <remarks>Non-finite or non-positive values fall back to <c>320.0</c>.</remarks>
    [BindableProperty]
    public partial double MasterWidth { get; set; } = DefaultMasterWidth;

    /// <summary>
    /// Gets or sets a value indicating whether a vertical <see cref="WkDivider"/> separates the master and detail panes in two-pane mode. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowDivider { get; set; } = true;

    /// <summary>
    /// Gets or sets the minimum container width at which the layout switches to two-pane mode. Defaults to <see cref="WkBreakpoints.Expanded"/>.
    /// </summary>
    /// <remarks>Non-finite or non-positive values fall back to <see cref="WkBreakpoints.Expanded"/>.</remarks>
    [BindableProperty]
    public partial double ExpandedBreakpoint { get; set; } = WkBreakpoints.Expanded;

    /// <summary>
    /// Gets a value indicating whether both master and detail panes are currently displayed side by side.
    /// </summary>
    public bool IsTwoPane { get; private set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(MasterContent):
                _masterHost.Content = MasterContent;
                break;
            case nameof(DetailContent):
                _detailHost.Content = DetailContent;
                ApplyLayoutState();
                break;
            case nameof(EmptyDetailContent):
                _emptyDetailHost.Content = EmptyDetailContent;
                ApplyLayoutState();
                break;
            case nameof(HasSelection):
            case nameof(MasterWidth):
            case nameof(ShowDivider):
                ApplyLayoutState();
                break;
            case nameof(ExpandedBreakpoint):
                EvaluateBreakpoint();
                break;
        }
    }

    private void OnLayoutSizeChanged(object? sender, EventArgs e)
    {
        EvaluateBreakpoint();
    }

    private void EvaluateBreakpoint()
    {
        if (Width <= 0.0)
        {
            return;
        }

        double safeBreakpoint =
            double.IsFinite(ExpandedBreakpoint) && ExpandedBreakpoint > 0.0
                ? ExpandedBreakpoint
                : WkBreakpoints.Expanded;
        bool twoPane = Width >= safeBreakpoint;
        if (twoPane != IsTwoPane)
        {
            IsTwoPane = twoPane;
            ApplyLayoutState();
            OnPropertyChanged(nameof(IsTwoPane));
            LayoutModeChanged?.Invoke(this, IsTwoPane);
        }
    }

    private void ApplyLayoutState()
    {
        double safeMasterWidth =
            double.IsFinite(MasterWidth) && MasterWidth > 0.0 ? MasterWidth : DefaultMasterWidth;
        bool showEmptyDetail = !HasSelection && EmptyDetailContent is not null;

        _detailHost.IsVisible = !showEmptyDetail;
        _emptyDetailHost.IsVisible = showEmptyDetail;

        if (IsTwoPane)
        {
            _masterCol.Width = new GridLength(safeMasterWidth);
            _dividerCol.Width = ShowDivider ? GridLength.Auto : new GridLength(0.0);
            _detailCol.Width = GridLength.Star;
            _masterHost.IsVisible = true;
            _divider.IsVisible = ShowDivider;
            _detailSlot.IsVisible = true;
            return;
        }

        _dividerCol.Width = new GridLength(0.0);
        _divider.IsVisible = false;
        if (HasSelection)
        {
            _masterCol.Width = new GridLength(0.0);
            _detailCol.Width = GridLength.Star;
            _masterHost.IsVisible = false;
            _detailSlot.IsVisible = true;
        }
        else
        {
            _masterCol.Width = GridLength.Star;
            _detailCol.Width = new GridLength(0.0);
            _masterHost.IsVisible = true;
            _detailSlot.IsVisible = false;
        }
    }
}
