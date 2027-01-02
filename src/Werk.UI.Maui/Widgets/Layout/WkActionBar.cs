using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Responsive action footer that places actions horizontally on wide layouts (leading at start, secondary and primary at end) and stacks them full-width on compact viewports below <see cref="MediumBreakpoint"/>.
/// Commonly used at the bottom of forms, dialogs, and side sheets.
/// </summary>
public sealed partial class WkActionBar : ContentView
{
    private readonly WkDivider _topDivider;
    private readonly ContentView _host;
    private readonly Grid _wideRow;
    private readonly VerticalStackLayout _compactStack;
    private LayoutOptions? _primaryOrigHorizontal;
    private LayoutOptions? _secondaryOrigHorizontal;
    private LayoutOptions? _leadingOrigHorizontal;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkActionBar"/> class.
    /// </summary>
    public WkActionBar()
    {
        _topDivider = new WkDivider { IsVisible = false };
        _wideRow = new Grid
        {
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Star,
                GridLength.Auto,
                GridLength.Auto
            ),
            ColumnSpacing = Spacings.Space150,
            VerticalOptions = LayoutOptions.Center,
        };
        _compactStack = new VerticalStackLayout { Spacing = Spacings.Space100 };
        _host = new ContentView { Content = _wideRow };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space150,
            Children = { _topDivider, _host },
        };

        SizeChanged += OnActionBarSizeChanged;
        ApplyLayout(isStacked: false, forceRebuild: true);
    }

    /// <summary>
    /// Occurs when the responsive layout switches between horizontal and stacked modes.
    /// </summary>
    /// <remarks>
    /// The event argument is <see langword="true"/> when actions are stacked vertically and <see langword="false"/> when arranged horizontally.
    /// </remarks>
    public event EventHandler<bool>? LayoutModeChanged;

    /// <summary>
    /// Gets or sets the primary action view, positioned at the end in horizontal mode and first in stacked mode.
    /// </summary>
    [BindableProperty]
    public partial View? PrimaryAction { get; set; }

    /// <summary>
    /// Gets or sets the secondary action view, positioned before <see cref="PrimaryAction"/> in horizontal mode and second in stacked mode.
    /// </summary>
    [BindableProperty]
    public partial View? SecondaryAction { get; set; }

    /// <summary>
    /// Gets or sets the leading action view, positioned at the start in horizontal mode and last in stacked mode.
    /// </summary>
    [BindableProperty]
    public partial View? LeadingAction { get; set; }

    /// <summary>
    /// Gets or sets the spacing, in device-independent units, between action views in both horizontal and stacked layouts.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Spacings.Space150"/>. Negative or non-finite values fall back to <c>0</c>.
    /// </remarks>
    [BindableProperty]
    public partial double Spacing { get; set; } = Spacings.Space150;

    /// <summary>
    /// Gets or sets the width threshold, in device-independent units, below which actions stack vertically.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkBreakpoints.Medium"/>. Non-positive or non-finite values fall back to <see cref="WkBreakpoints.Medium"/>.
    /// </remarks>
    [BindableProperty]
    public partial double MediumBreakpoint { get; set; } = WkBreakpoints.Medium;

    /// <summary>
    /// Gets or sets a value indicating whether a horizontal <see cref="WkDivider"/> is shown above the action row.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="false"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowTopDivider { get; set; }

    /// <summary>
    /// Gets a value indicating whether the action bar is currently arranged in stacked vertical mode.
    /// </summary>
    public bool IsStacked { get; private set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(PrimaryAction):
                _primaryOrigHorizontal = PrimaryAction?.HorizontalOptions;
                ApplyLayout(IsStacked, forceRebuild: true);
                break;
            case nameof(SecondaryAction):
                _secondaryOrigHorizontal = SecondaryAction?.HorizontalOptions;
                ApplyLayout(IsStacked, forceRebuild: true);
                break;
            case nameof(LeadingAction):
                _leadingOrigHorizontal = LeadingAction?.HorizontalOptions;
                ApplyLayout(IsStacked, forceRebuild: true);
                break;
            case nameof(Spacing):
            {
                double safeSpacing = double.IsFinite(Spacing) && Spacing >= 0.0 ? Spacing : 0.0;
                _wideRow.ColumnSpacing = safeSpacing;
                _compactStack.Spacing = safeSpacing;
                break;
            }
            case nameof(MediumBreakpoint):
                EvaluateBreakpoint();
                break;
            case nameof(ShowTopDivider):
                _topDivider.IsVisible = ShowTopDivider;
                break;
        }
    }

    private void OnActionBarSizeChanged(object? sender, EventArgs e)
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
            double.IsFinite(MediumBreakpoint) && MediumBreakpoint > 0.0
                ? MediumBreakpoint
                : WkBreakpoints.Medium;
        bool stacked = Width < safeBreakpoint;
        if (stacked != IsStacked)
        {
            ApplyLayout(stacked, forceRebuild: true);
            LayoutModeChanged?.Invoke(this, IsStacked);
        }
    }

    private void ApplyLayout(bool isStacked, bool forceRebuild)
    {
        bool changed = IsStacked != isStacked;
        IsStacked = isStacked;

        if (!forceRebuild && !changed)
        {
            return;
        }

        _wideRow.Children.Clear();
        _compactStack.Children.Clear();

        if (isStacked)
        {
            if (PrimaryAction is { } primary)
            {
                primary.HorizontalOptions = LayoutOptions.Fill;
                _compactStack.Children.Add(primary);
            }

            if (SecondaryAction is { } secondary)
            {
                secondary.HorizontalOptions = LayoutOptions.Fill;
                _compactStack.Children.Add(secondary);
            }

            if (LeadingAction is { } leading)
            {
                leading.HorizontalOptions = LayoutOptions.Fill;
                _compactStack.Children.Add(leading);
            }

            _host.Content = _compactStack;
        }
        else
        {
            if (LeadingAction is { } leading)
            {
                leading.HorizontalOptions = _leadingOrigHorizontal ?? LayoutOptions.Start;
                Grid.SetColumn(leading, 0);
                _wideRow.Children.Add(leading);
            }

            if (SecondaryAction is { } secondary)
            {
                secondary.HorizontalOptions = _secondaryOrigHorizontal ?? LayoutOptions.End;
                Grid.SetColumn(secondary, 2);
                _wideRow.Children.Add(secondary);
            }

            if (PrimaryAction is { } primary)
            {
                primary.HorizontalOptions = _primaryOrigHorizontal ?? LayoutOptions.End;
                Grid.SetColumn(primary, 3);
                _wideRow.Children.Add(primary);
            }

            _host.Content = _wideRow;
        }

        if (changed)
        {
            OnPropertyChanged(nameof(IsStacked));
        }
    }
}
