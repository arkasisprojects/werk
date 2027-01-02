using System;
using System.Windows.Input;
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
/// Standardized four-slot horizontal row (leading icon or slot, title and subtitle, trailing text or slot, and chevron) with optional ripple interaction.
/// Designed to stack inside <see cref="WkSection"/>, <see cref="WkCard"/>, or a <see cref="CollectionView"/>.
/// </summary>
public sealed partial class WkListRow : ContentView
{
    private const double MaxTrailingLabelWidth = 140.0;

    private readonly SfEffectsView _effectsView;
    private readonly Grid _rowGrid;
    private readonly ContentView _leadingSlot;
    private readonly WkIcon _leadingIcon;
    private readonly WkLabel _titleLabel;
    private readonly WkLabel _subtitleLabel;
    private readonly ContentView _trailingSlot;
    private readonly WkLabel _trailingLabel;
    private readonly WkIcon _chevronIcon;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;
    private EventHandler? _clicked;

    /// <summary>
    /// Initializes a new instance of <see cref="WkListRow"/>.
    /// </summary>
    public WkListRow()
    {
        Content = WkToneResources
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
                        new Grid
                        {
                            Children =
                            {
                                new WkIcon { Size = WkSize.Medium, Tone = LeadingTone }
                                    .Margins(right: Spacings.Space150)
                                    .CenterVertical()
                                    .IsVisible(false)
                                    .Assign(out _leadingIcon),
                                new ContentView()
                                    .Margins(right: Spacings.Space150)
                                    .CenterVertical()
                                    .IsVisible(false)
                                    .Assign(out _leadingSlot),
                            },
                        }
                            .CenterVertical()
                            .Column(0),
                        new VerticalStackLayout
                        {
                            Spacing = Spacings.Space25,
                            Children =
                            {
                                new WkLabel
                                {
                                    Variant = WkLabelVariant.BodyMedium,
                                    MaxLines = 2,
                                    LineBreakMode = LineBreakMode.TailTruncation,
                                }.Assign(out _titleLabel),
                                new WkLabel
                                {
                                    Variant = WkLabelVariant.BodySmall,
                                    Tone = WkTone.Muted,
                                    MaxLines = 2,
                                    LineBreakMode = LineBreakMode.TailTruncation,
                                }
                                    .IsVisible(false)
                                    .Assign(out _subtitleLabel),
                            },
                        }
                            .CenterVertical()
                            .Column(1),
                        new Grid
                        {
                            Children =
                            {
                                new WkLabel
                                {
                                    Variant = WkLabelVariant.BodySmall,
                                    Tone = WkTone.Muted,
                                    MaxLines = 1,
                                    LineBreakMode = LineBreakMode.TailTruncation,
                                    MaximumWidthRequest = MaxTrailingLabelWidth,
                                }
                                    .Margins(left: Spacings.Space150)
                                    .CenterVertical()
                                    .IsVisible(false)
                                    .Assign(out _trailingLabel),
                                new ContentView()
                                    .Margins(left: Spacings.Space150)
                                    .CenterVertical()
                                    .IsVisible(false)
                                    .Assign(out _trailingSlot),
                            },
                        }
                            .CenterVertical()
                            .Column(2),
                        new WkIcon
                        {
                            Glyph = MaterialGlyphs.ChevronRight,
                            Size = WkSize.Medium,
                            Tone = WkTone.Muted,
                        }
                            .Margins(left: Spacings.Space100)
                            .CenterVertical()
                            .IsVisible(false)
                            .Assign(out _chevronIcon)
                            .Column(3),
                    },
                }
                    .MinHeight(ControlSizes.HeaderMinHeight)
                    .Assign(out _rowGrid),
                isInteractive: false
            )
            .Assign(out _effectsView);

        ContentPadding = new Thickness(Spacings.Space200, Spacings.Space150);

        _pointer = new(_effectsView, UpdateHoverVisuals);
        _effectsView.TouchUp += OnRowTouchUp;
        _commandSubscription = new(this, UpdateInteractivity);
        WkAccessibility.SetDecorative(_leadingIcon);
        WkAccessibility.SetDecorative(_chevronIcon);
        UpdateInteractivity();
    }

    /// <summary>
    /// Occurs when an enabled, interactive row is activated.
    /// </summary>
    /// <remarks>Subscribing to this event enables interactive ripple feedback and forwarded accessibility semantics.</remarks>
    public event EventHandler? Clicked
    {
        add
        {
            _clicked += value;
            UpdateInteractivity();
        }
        remove
        {
            _clicked -= value;
            UpdateInteractivity();
        }
    }

    /// <summary>
    /// Gets or sets the optional glyph rendered in the leading slot when <see cref="LeadingContent"/> is <see langword="null"/>.
    /// </summary>
    [BindableProperty]
    public partial string? LeadingGlyph { get; set; }

    /// <summary>
    /// Gets or sets the visual tone applied to <see cref="LeadingGlyph"/>. Defaults to <see cref="WkTone.Muted"/>.
    /// </summary>
    [BindableProperty]
    public partial WkTone LeadingTone { get; set; } = WkTone.Muted;

    /// <summary>
    /// Gets or sets a custom view rendered in the leading slot.
    /// </summary>
    /// <remarks>Takes precedence over <see cref="LeadingGlyph"/> when set.</remarks>
    [BindableProperty]
    public partial View? LeadingContent { get; set; }

    /// <summary>
    /// Gets or sets the primary row title text. Defaults to <see cref="string.Empty"/>.
    /// </summary>
    [BindableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional secondary subtitle displayed beneath <see cref="Title"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Subtitle { get; set; }

    /// <summary>
    /// Gets or sets the optional text rendered in the trailing slot when <see cref="TrailingContent"/> is <see langword="null"/>.
    /// </summary>
    [BindableProperty]
    public partial string? TrailingText { get; set; }

    /// <summary>
    /// Gets or sets a custom view rendered in the trailing slot.
    /// </summary>
    /// <remarks>Takes precedence over <see cref="TrailingText"/> when set.</remarks>
    [BindableProperty]
    public partial View? TrailingContent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a trailing right chevron icon is displayed.
    /// </summary>
    [BindableProperty]
    public partial bool ShowChevron { get; set; }

    /// <summary>
    /// Gets or sets the internal padding of the row layout.
    /// </summary>
    /// <remarks>Initialized to <see cref="Spacings.Space200"/> horizontally and <see cref="Spacings.Space150"/> vertically.</remarks>
    [BindableProperty]
    public partial Thickness ContentPadding { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the row is activated.
    /// </summary>
    /// <remarks>Setting a command enables interactive behavior and binds the row's enabled state to <see cref="ICommand.CanExecute"/>.</remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="Command"/>.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the row exhibits interactive ripple feedback even without a <see cref="Command"/> or <see cref="Clicked"/> handler.
    /// </summary>
    [BindableProperty]
    public partial bool IsInteractive { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(LeadingGlyph):
            case nameof(LeadingTone):
            case nameof(LeadingContent):
                UpdateLeading();
                break;
            case nameof(Title):
                _titleLabel.Text = Title ?? string.Empty;
                UpdateAccessibility();
                break;
            case nameof(Subtitle):
                _subtitleLabel.Text = Subtitle ?? string.Empty;
                _subtitleLabel.IsVisible = !string.IsNullOrWhiteSpace(Subtitle);
                UpdateAccessibility();
                break;
            case nameof(TrailingText):
            case nameof(TrailingContent):
                UpdateTrailing();
                UpdateAccessibility();
                break;
            case nameof(ShowChevron):
                _chevronIcon.IsVisible = ShowChevron;
                break;
            case nameof(ContentPadding):
                _rowGrid.Padding = ContentPadding;
                break;
            case nameof(Command):
                _commandSubscription.Set(Command);
                UpdateInteractivity();
                break;
            case nameof(CommandParameter):
            case nameof(IsInteractive):
            case nameof(IsEnabled):
                UpdateInteractivity();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private void OnRowTouchUp(object? sender, EventArgs e)
    {
        if (!IsCanTap())
        {
            UpdateInteractivity();
            return;
        }

        Command?.Execute(CommandParameter);
        _clicked?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateLeading()
    {
        if (LeadingContent is not null)
        {
            _leadingSlot.Content = LeadingContent;
            _leadingSlot.IsVisible = true;
            _leadingIcon.IsVisible = false;
        }
        else if (!string.IsNullOrEmpty(LeadingGlyph))
        {
            _leadingSlot.Content = null;
            _leadingSlot.IsVisible = false;
            _leadingIcon.Glyph = LeadingGlyph;
            _leadingIcon.Tone = LeadingTone;
            _leadingIcon.IsVisible = true;
        }
        else
        {
            _leadingSlot.Content = null;
            _leadingSlot.IsVisible = false;
            _leadingIcon.IsVisible = false;
        }
    }

    private void UpdateTrailing()
    {
        if (TrailingContent is not null)
        {
            _trailingSlot.Content = TrailingContent;
            _trailingSlot.IsVisible = true;
            _trailingLabel.IsVisible = false;
        }
        else if (!string.IsNullOrWhiteSpace(TrailingText))
        {
            _trailingSlot.Content = null;
            _trailingSlot.IsVisible = false;
            _trailingLabel.Text = TrailingText;
            _trailingLabel.IsVisible = true;
        }
        else
        {
            _trailingSlot.Content = null;
            _trailingSlot.IsVisible = false;
            _trailingLabel.IsVisible = false;
        }
    }

    private bool HasInteractiveBehavior()
    {
        return IsInteractive || Command is not null || _clicked is not null;
    }

    private bool IsCanTap()
    {
        return IsEnabled
            && _commandSubscription.CanExecute(CommandParameter)
            && HasInteractiveBehavior();
    }

    private void UpdateHoverVisuals()
    {
        WkToneResources.SetDynamicBackground(
            _effectsView,
            _pointer.IsHovered && IsCanTap() ? ColorKeys.OnSurfaceStateLayerHover : null
        );
    }

    private void UpdateInteractivity()
    {
        bool effectiveEnabled = IsEnabled && _commandSubscription.CanExecute(CommandParameter);
        _leadingIcon.IsEnabled = effectiveEnabled;
        _leadingSlot.IsEnabled = effectiveEnabled;
        _titleLabel.IsEnabled = effectiveEnabled;
        _subtitleLabel.IsEnabled = effectiveEnabled;
        _trailingLabel.IsEnabled = effectiveEnabled;
        _trailingSlot.IsEnabled = effectiveEnabled;
        _chevronIcon.IsEnabled = effectiveEnabled;

        bool canTap = effectiveEnabled && HasInteractiveBehavior();
        if (!canTap)
        {
            _pointer.Reset();
        }

        WkToneResources.SetInteractive(_effectsView, canTap);
        UpdateHoverVisuals();
        UpdateAccessibility();
    }

    private void UpdateAccessibility()
    {
        if (HasInteractiveBehavior())
        {
            WkAccessibility.SetDecorative(_titleLabel);
            WkAccessibility.SetDecorative(_subtitleLabel);
            WkAccessibility.SetDecorative(_trailingLabel);
            WkAccessibility.ForwardSemantics(
                this,
                _effectsView,
                fallbackDescription: WkAccessibility.JoinParts(Title, Subtitle, TrailingText)
            );
        }
        else
        {
            WkAccessibility.ClearDecorative(_titleLabel);
            WkAccessibility.ClearDecorative(_subtitleLabel);
            WkAccessibility.ClearDecorative(_trailingLabel);
            WkAccessibility.SetSemantics(_effectsView, null, null);
        }
    }
}
