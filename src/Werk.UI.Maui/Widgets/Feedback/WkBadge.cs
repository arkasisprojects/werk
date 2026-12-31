using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Compact pill counter or status dot for highlighting counts or states.
/// Commonly placed in <see cref="Layout.WkListRow"/> trailing slots or alongside <see cref="Typography.WkIcon"/> and <see cref="Layout.WkTabs"/>.
/// </summary>
public sealed partial class WkBadge : Border
{
    private const double DotSize = 8.0;
    private const double PillMinWidth = 20.0;

    private readonly RoundRectangle _strokeShape;
    private readonly BoxView _dotSpacer;
    private readonly WkLabel _label;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBadge"/> class.
    /// </summary>
    public WkBadge()
    {
        _strokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) };
        StrokeThickness = ControlSizes.StrokeNone;
        Stroke = Brush.Transparent;
        StrokeShape = _strokeShape;
        this.Start().CenterVertical();

        Content = new Grid
        {
            Children =
            {
                new BoxView
                {
                    Color = Colors.Transparent,
                    WidthRequest = DotSize,
                    HeightRequest = DotSize,
                    MinimumWidthRequest = DotSize,
                    MinimumHeightRequest = DotSize,
                    IsVisible = false,
                    InputTransparent = true,
                }
                    .Center()
                    .Assign(out _dotSpacer),
                new WkLabel { Variant = WkLabelVariant.LabelSmall }
                    .Center()
                    .Assign(out _label),
            },
        };

        WkAccessibility.SetDecorative(_dotSpacer);
        ApplyAppearance();
    }

    /// <summary>
    /// Gets or sets the text displayed inside the pill badge.
    /// </summary>
    /// <remarks>
    /// Ignored when <see cref="IsDot"/> is <see langword="true"/>. When null or empty and <see cref="IsDot"/> is <see langword="false"/>, the badge collapses with no background.
    /// </remarks>
    [BindableProperty]
    public partial string? Text { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the badge renders as a compact 8 DIP status dot instead of a text pill.
    /// </summary>
    [BindableProperty]
    public partial bool IsDot { get; set; }

    /// <summary>
    /// Gets or sets the semantic color tone applied to the badge.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Primary"/>. Dot mode uses the tone foreground color; pill mode uses the container and on-container colors.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Primary;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Text):
            case nameof(IsDot):
            case nameof(Tone):
                ApplyAppearance();
                break;
            case nameof(IsEnabled):
                _label.IsEnabled = IsEnabled;
                ApplyAppearance();
                break;
            default:
                if (propertyName == SemanticProperties.DescriptionProperty.PropertyName)
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private void ApplyAppearance()
    {
        (string fgKey, string containerKey, string onContainerKey) = WkToneResources.Resolve(Tone);

        if (IsDot)
        {
            _label.IsVisible = false;
            _dotSpacer.IsVisible = true;
            Padding = Thickness.Zero;
            MinimumWidthRequest = DotSize;
            MinimumHeightRequest = DotSize;
            _strokeShape.CornerRadius = new CornerRadius(DotSize * 0.5);
            WkToneResources.SetDynamicBackground(
                this,
                IsEnabled ? fgKey : ColorKeys.OnSurfaceDisabled
            );
        }
        else if (string.IsNullOrEmpty(Text))
        {
            _dotSpacer.IsVisible = false;
            _label.IsVisible = false;
            _label.Text = string.Empty;
            Padding = Thickness.Zero;
            MinimumWidthRequest = 0.0;
            MinimumHeightRequest = 0.0;
            WkToneResources.SetDynamicBackground(this, null);
        }
        else
        {
            _dotSpacer.IsVisible = false;
            _label.IsVisible = true;
            _label.Text = Text;
            MinimumWidthRequest = PillMinWidth;
            ClearValue(MinimumHeightRequestProperty);
            _strokeShape.CornerRadius = new CornerRadius(CornerRadii.Full);
            Padding = new Thickness(Spacings.Space100, Spacings.Space25);
            WkToneResources.SetDynamicBackground(
                this,
                IsEnabled ? containerKey : ColorKeys.OnSurfaceDisabledContainer
            );
            _label.CustomColorKey = IsEnabled ? onContainerKey : ColorKeys.OnSurfaceDisabled;
        }

        UpdateAccessibility();
    }

    private void UpdateAccessibility()
    {
        if (
            (IsDot || string.IsNullOrEmpty(Text))
            && string.IsNullOrWhiteSpace(SemanticProperties.GetDescription(this))
        )
        {
            WkAccessibility.SetDecorative(this);
        }
        else
        {
            WkAccessibility.ClearDecorative(this);
        }
    }
}
