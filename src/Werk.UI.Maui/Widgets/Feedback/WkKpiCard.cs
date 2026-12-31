using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Dashboard metric tile framed in a <see cref="WkCard"/> with title, prominent value, optional icon badge, trend delta pill, and subtitle.
/// Supports optional tap interaction via <see cref="IsInteractive"/>, <see cref="Command"/>, or <see cref="Clicked"/>.
/// </summary>
public sealed partial class WkKpiCard : ContentView
{
    private const double IconBadgeSize = 36.0;

    private readonly WkCard _card;
    private readonly WkLabel _titleLabel;
    private readonly Grid _iconBadge;
    private readonly Border _iconBadgeBg;
    private readonly WkIcon _icon;
    private readonly WkLabel _valueLabel;
    private readonly HorizontalStackLayout _footerRow;
    private readonly Border _deltaPill;
    private readonly WkIcon _deltaIcon;
    private readonly WkLabel _deltaLabel;
    private readonly WkLabel _subtitleLabel;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkKpiCard"/> class.
    /// </summary>
    public WkKpiCard()
    {
        _titleLabel = new WkLabel
        {
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
        };

        _iconBadgeBg = new Border
        {
            InputTransparent = true,
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
        };
        _icon = new WkIcon { Size = WkSize.Small, InputTransparent = true };
        _iconBadge = new Grid
        {
            WidthRequest = IconBadgeSize,
            HeightRequest = IconBadgeSize,
            IsVisible = false,
            Children = { _iconBadgeBg, _icon.Center() },
        };

        _valueLabel = new WkLabel
        {
            Variant = WkLabelVariant.HeadlineMedium,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
        };

        _deltaIcon = new WkIcon { Size = WkSize.Small, InputTransparent = true };
        _deltaLabel = new WkLabel { Variant = WkLabelVariant.LabelSmall, InputTransparent = true };
        _deltaPill = new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            Padding = new Thickness(Spacings.Space75, Spacings.Space25),
            IsVisible = false,
            Content = new HorizontalStackLayout
            {
                Spacing = Spacings.Space25,
                VerticalOptions = LayoutOptions.Center,
                Children = { _deltaIcon.CenterVertical(), _deltaLabel.CenterVertical() },
            },
        };

        _subtitleLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelSmall,
            Tone = WkTone.Muted,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
            IsVisible = false,
        };

        _footerRow = new HorizontalStackLayout
        {
            Spacing = Spacings.Space100,
            VerticalOptions = LayoutOptions.Center,
            IsVisible = false,
            Children = { _deltaPill.CenterVertical(), _subtitleLabel.CenterVertical() },
        };

        Grid headerRow = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            Children =
            {
                _titleLabel.CenterVertical().Column(0),
                _iconBadge.CenterVertical().Column(1),
            },
        };

        _card = new WkCard
        {
            Variant = CardVariant,
            IsInteractive = IsInteractive,
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children = { headerRow, _valueLabel, _footerRow },
            },
        };
        _card.Clicked += (_, _) => Clicked?.Invoke(this, EventArgs.Empty);
        Content = _card;

        UpdateAppearance();
    }

    /// <summary>
    /// Occurs when the underlying card is tapped while <see cref="IsInteractive"/> and enabled.
    /// </summary>
    public event EventHandler? Clicked;

    /// <summary>
    /// Gets or sets the metric label displayed in the card header.
    /// </summary>
    [BindableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the prominent formatted metric value.
    /// </summary>
    [BindableProperty]
    public partial string Value { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional secondary context displayed beside the delta pill in the footer row.
    /// </summary>
    [BindableProperty]
    public partial string? Subtitle { get; set; }

    /// <summary>
    /// Gets or sets the optional icon glyph displayed inside the top-end badge.
    /// </summary>
    /// <remarks>
    /// The icon badge is hidden when null or empty.
    /// </remarks>
    [BindableProperty]
    public partial string? Glyph { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone applied to the icon badge background and glyph.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone GlyphTone { get; set; } = WkTone.Primary;

    /// <summary>
    /// Gets or sets optional trend text displayed inside the footer delta pill.
    /// </summary>
    /// <remarks>
    /// The delta pill is hidden when null or whitespace.
    /// </remarks>
    [BindableProperty]
    public partial string? DeltaText { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone applied to the delta pill and its default trend glyph.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Success"/>. When <see cref="DeltaGlyph"/> is unset, <see cref="WkTone.Error"/> selects <see cref="MaterialGlyphs.TrendingDown"/>, <see cref="WkTone.Muted"/> and <see cref="WkTone.Default"/> select <see cref="MaterialGlyphs.TrendingFlat"/>, and other tones select <see cref="MaterialGlyphs.TrendingUp"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone DeltaTone { get; set; } = WkTone.Success;

    /// <summary>
    /// Gets or sets an explicit glyph overriding the default trend icon inside the delta pill.
    /// </summary>
    [BindableProperty]
    public partial string? DeltaGlyph { get; set; }

    /// <summary>
    /// Gets or sets the visual card style forwarded to the inner <see cref="WkCard"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkCardVariant.Outlined"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkCardVariant CardVariant { get; set; } = WkCardVariant.Outlined;

    /// <summary>
    /// Gets or sets a value indicating whether the card responds to pointer and tap interactions.
    /// </summary>
    [BindableProperty]
    public partial bool IsInteractive { get; set; }

    /// <summary>
    /// Gets or sets the command forwarded to the inner <see cref="WkCard"/> when activated.
    /// </summary>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter forwarded to <see cref="Command"/>.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Title):
                _titleLabel.Text = Title ?? string.Empty;
                break;
            case nameof(Value):
                _valueLabel.Text = Value ?? string.Empty;
                break;
            case nameof(CardVariant):
                _card.Variant = CardVariant;
                break;
            case nameof(IsInteractive):
                _card.IsInteractive = IsInteractive;
                break;
            case nameof(Command):
                _card.Command = Command;
                break;
            case nameof(CommandParameter):
                _card.CommandParameter = CommandParameter;
                break;
            case nameof(Subtitle):
            case nameof(Glyph):
            case nameof(GlyphTone):
            case nameof(DeltaText):
            case nameof(DeltaTone):
            case nameof(DeltaGlyph):
            case nameof(IsEnabled):
                UpdateAppearance();
                break;
        }
    }

    private string ResolveDeltaGlyph()
    {
        return !string.IsNullOrEmpty(DeltaGlyph)
            ? DeltaGlyph
            : DeltaTone switch
            {
                WkTone.Error => MaterialGlyphs.TrendingDown,
                WkTone.Muted or WkTone.Default => MaterialGlyphs.TrendingFlat,
                _ => MaterialGlyphs.TrendingUp,
            };
    }

    private (string BgKey, string FgKey) ResolveContainerColors(WkTone tone)
    {
        if (!IsEnabled)
        {
            return (ColorKeys.OnSurfaceDisabledContainer, ColorKeys.OnSurfaceDisabled);
        }

        (_, string containerKey, string onContainerKey) = WkToneResources.Resolve(tone);
        return (containerKey, onContainerKey);
    }

    private void UpdateAppearance()
    {
        _card.IsEnabled = IsEnabled;
        _titleLabel.IsEnabled = IsEnabled;
        _valueLabel.IsEnabled = IsEnabled;
        _subtitleLabel.IsEnabled = IsEnabled;

        bool hasGlyph = !string.IsNullOrEmpty(Glyph);
        _iconBadge.IsVisible = hasGlyph;
        if (hasGlyph)
        {
            _icon.Glyph = Glyph ?? string.Empty;
            (string bgKey, string fgKey) = ResolveContainerColors(GlyphTone);
            WkToneResources.SetDynamicBackground(_iconBadgeBg, bgKey);
            _icon.CustomColorKey = fgKey;
        }

        bool hasDelta = !string.IsNullOrWhiteSpace(DeltaText);
        _deltaPill.IsVisible = hasDelta;
        if (hasDelta)
        {
            _deltaLabel.Text = DeltaText ?? string.Empty;
            _deltaIcon.Glyph = ResolveDeltaGlyph();
            (string bgKey, string fgKey) = ResolveContainerColors(DeltaTone);
            WkToneResources.SetDynamicBackground(_deltaPill, bgKey);
            _deltaIcon.CustomColorKey = fgKey;
            _deltaLabel.CustomColorKey = fgKey;
        }

        bool hasSubtitle = !string.IsNullOrWhiteSpace(Subtitle);
        _subtitleLabel.Text = Subtitle ?? string.Empty;
        _subtitleLabel.IsVisible = hasSubtitle;
        _footerRow.IsVisible = hasDelta || hasSubtitle;
    }
}
