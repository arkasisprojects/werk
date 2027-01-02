using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Collapsible <see cref="WkCard"/> with an interactive header, animated chevron, and expandable body content for progressive disclosure.
/// </summary>
public sealed partial class WkExpander : ContentView
{
    private const double ExpandedChevronRotation = 180.0;

    private readonly WkCard _card;
    private readonly SfEffectsView _headerEffects;
    private readonly WkIcon _leadingIcon;
    private readonly WkLabel _titleLabel;
    private readonly WkLabel _subtitleLabel;
    private readonly ContentView _trailingSlot;
    private readonly WkIcon _chevronIcon;
    private readonly WkDivider _divider;
    private readonly ContentView _bodySlot;
    private readonly WkPointerState _pointer;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkExpander"/> class.
    /// </summary>
    public WkExpander()
    {
        Content = new WkCard
        {
            Variant = CardVariant,
            Content = new VerticalStackLayout
            {
                Spacing = 0.0,
                Children =
                {
                    WkToneResources
                        .CreateEffectsView(
                            new Grid
                            {
                                ColumnSpacing = 0.0,
                                ColumnDefinitions = GridRowsColumns.Columns.Define(
                                    GridLength.Auto,
                                    GridLength.Star,
                                    GridLength.Auto,
                                    GridLength.Auto
                                ),
                                Children =
                                {
                                    new WkIcon { Size = WkSize.Medium, Tone = LeadingTone }
                                        .Margins(right: Spacings.Space150)
                                        .CenterVertical()
                                        .IsVisible(false)
                                        .Assign(out _leadingIcon)
                                        .Column(0),
                                    new VerticalStackLayout
                                    {
                                        Spacing = Spacings.Space25,
                                        Children =
                                        {
                                            new WkLabel
                                            {
                                                Variant = WkLabelVariant.TitleMedium,
                                                MaxLines = 2,
                                                LineBreakMode = LineBreakMode.TailTruncation,
                                            }.Assign(out _titleLabel),
                                            new WkLabel
                                            {
                                                Variant = WkLabelVariant.BodySmall,
                                                Tone = WkTone.Muted,
                                            }
                                                .IsVisible(false)
                                                .Assign(out _subtitleLabel),
                                        },
                                    }
                                        .CenterVertical()
                                        .Column(1),
                                    new ContentView()
                                        .Margins(left: Spacings.Space150)
                                        .CenterVertical()
                                        .IsVisible(false)
                                        .Assign(out _trailingSlot)
                                        .Column(2),
                                    new WkIcon
                                    {
                                        Glyph = MaterialGlyphs.KeyboardArrowDown,
                                        Size = WkSize.Medium,
                                        Tone = WkTone.Muted,
                                    }
                                        .Margins(left: Spacings.Space100)
                                        .CenterVertical()
                                        .Assign(out _chevronIcon)
                                        .Column(3),
                                },
                            }
                                .MinHeight(ControlSizes.HeaderMinHeight)
                                .Padding(Spacings.Space200, Spacings.Space150)
                        )
                        .Assign(out _headerEffects),
                    new WkDivider().IsVisible(false).Assign(out _divider),
                    new ContentView()
                        .Padding(Spacings.Space200, Spacings.Space150)
                        .IsVisible(false)
                        .Assign(out _bodySlot),
                },
            },
        }
            .Padding(0)
            .Assign(out _card);

        _pointer = new(_headerEffects, UpdateHoverVisuals);
        _headerEffects.TouchUp += OnHeaderTouchUp;
        Unloaded += OnExpanderUnloaded;
        WkAccessibility.SetDecorative(_leadingIcon);
        WkAccessibility.SetDecorative(_titleLabel);
        WkAccessibility.SetDecorative(_subtitleLabel);
        WkAccessibility.SetDecorative(_chevronIcon);
        WkAccessibility.SetDecorative(_divider);
        UpdateExpandedVisuals(animate: false);
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when <see cref="IsExpanded"/> changes.
    /// </summary>
    public event EventHandler<bool>? ExpandedChanged;

    /// <summary>
    /// Gets or sets the primary header title text.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="string.Empty"/>.
    /// </remarks>
    [BindableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional secondary text displayed beneath <see cref="Title"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Subtitle { get; set; }

    /// <summary>
    /// Gets or sets the optional glyph displayed before the header text.
    /// </summary>
    [BindableProperty]
    public partial string? LeadingGlyph { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone applied to the leading glyph.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Muted"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone LeadingTone { get; set; } = WkTone.Muted;

    /// <summary>
    /// Gets or sets the optional view displayed in the header before the expansion chevron.
    /// </summary>
    [BindableProperty]
    public partial View? TrailingContent { get; set; }

    /// <summary>
    /// Gets or sets the collapsible content displayed below the header divider when <see cref="IsExpanded"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the expander body is visible.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. The divider and body slot appear only when both this property is <see langword="true"/> and <see cref="BodyContent"/> is non-null.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsExpanded { get; set; }

    /// <summary>
    /// Gets or sets the visual style variant applied to the enclosing <see cref="WkCard"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkCardVariant.Outlined"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkCardVariant CardVariant { get; set; } = WkCardVariant.Outlined;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Title):
                _titleLabel.Text = Title ?? string.Empty;
                UpdateAccessibility();
                break;
            case nameof(Subtitle):
                _subtitleLabel.Text = Subtitle ?? string.Empty;
                _subtitleLabel.IsVisible = !string.IsNullOrWhiteSpace(Subtitle);
                UpdateAccessibility();
                break;
            case nameof(LeadingGlyph):
            case nameof(LeadingTone):
                _leadingIcon.Glyph = LeadingGlyph ?? string.Empty;
                _leadingIcon.Tone = LeadingTone;
                _leadingIcon.IsVisible = !string.IsNullOrEmpty(LeadingGlyph);
                break;
            case nameof(TrailingContent):
                _trailingSlot.Content = TrailingContent;
                _trailingSlot.IsVisible = TrailingContent is not null;
                break;
            case nameof(BodyContent):
                _bodySlot.Content = BodyContent;
                UpdateExpandedVisuals(animate: false);
                break;
            case nameof(IsExpanded):
                UpdateExpandedVisuals(animate: IsLoaded);
                UpdateAccessibility();
                ExpandedChanged?.Invoke(this, IsExpanded);
                break;
            case nameof(CardVariant):
                _card.Variant = CardVariant;
                break;
            case nameof(IsEnabled):
                _card.IsEnabled = IsEnabled;
                WkToneResources.SetInteractive(_headerEffects, IsEnabled);
                if (!IsEnabled)
                {
                    _pointer.Reset();
                }

                _leadingIcon.IsEnabled = IsEnabled;
                _titleLabel.IsEnabled = IsEnabled;
                _subtitleLabel.IsEnabled = IsEnabled;
                _chevronIcon.IsEnabled = IsEnabled;
                _trailingSlot.IsEnabled = IsEnabled;
                _bodySlot.IsEnabled = IsEnabled;
                UpdateHoverVisuals();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private void OnExpanderUnloaded(object? sender, EventArgs e)
    {
        _chevronIcon.CancelAnimations();
        _chevronIcon.Rotation = IsExpanded ? ExpandedChevronRotation : 0.0;
    }

    private void UpdateHoverVisuals()
    {
        WkToneResources.SetDynamicBackground(
            _headerEffects,
            _pointer.IsHovered && IsEnabled ? ColorKeys.OnSurfaceStateLayerHover : null
        );
    }

    private void OnHeaderTouchUp(object? sender, EventArgs e)
    {
        if (IsEnabled)
        {
            IsExpanded = !IsExpanded;
        }
    }

    private void UpdateExpandedVisuals(bool animate)
    {
        bool showBody = IsExpanded && BodyContent is not null;
        _divider.IsVisible = showBody;
        _bodySlot.IsVisible = showBody;

        double targetRotation = IsExpanded ? ExpandedChevronRotation : 0.0;
        _chevronIcon.CancelAnimations();
        if (animate)
        {
            _ = _chevronIcon.RotateToAsync(targetRotation, Motion.Short3, Motion.Standard);
        }
        else
        {
            _chevronIcon.Rotation = targetRotation;
        }
    }

    private void UpdateAccessibility()
    {
        string state = IsExpanded ? WkUIStrings.Current.Expanded : WkUIStrings.Current.Collapsed;
        WkAccessibility.ForwardSemantics(
            this,
            _headerEffects,
            fallbackDescription: WkAccessibility.JoinParts(Title, Subtitle, state)
        );
    }
}
