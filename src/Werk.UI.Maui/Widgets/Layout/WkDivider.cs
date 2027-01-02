using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Horizontal or vertical hairline separator styled with the outline-variant token.
/// Automatically inserted between rows by <see cref="WkSection"/> and <see cref="Inputs.WkRadioGroup"/>.
/// </summary>
public sealed partial class WkDivider : BoxView
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WkDivider"/> class.
    /// </summary>
    public WkDivider()
    {
        SetDynamicResource(ColorProperty, ColorKeys.OutlineVariant);
        WkAccessibility.SetDecorative(this);
        ApplyOrientation(updateAlignment: true);
    }

    /// <summary>
    /// Gets or sets the layout axis along which the divider line extends.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkDividerOrientation.Horizontal"/>. Changing this property resets alignment options and clears the orthogonal size request.
    /// </remarks>
    [BindableProperty]
    public partial WkDividerOrientation Orientation { get; set; } = WkDividerOrientation.Horizontal;

    /// <summary>
    /// Gets or sets the stroke thickness of the divider line in device-independent units.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="ControlSizes.StrokeThin"/>. Non-positive or non-finite values fall back to <see cref="ControlSizes.StrokeThin"/>.
    /// </remarks>
    [BindableProperty]
    public partial double LineThickness { get; set; } = ControlSizes.StrokeThin;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == nameof(Orientation))
        {
            ApplyOrientation(updateAlignment: true);
        }
        else if (propertyName == nameof(LineThickness))
        {
            ApplyOrientation(updateAlignment: false);
        }
    }

    private void ApplyOrientation(bool updateAlignment)
    {
        double thickness =
            double.IsFinite(LineThickness) && LineThickness > 0.0
                ? LineThickness
                : ControlSizes.StrokeThin;
        if (Orientation == WkDividerOrientation.Vertical)
        {
            WidthRequest = thickness;
            ClearValue(HeightRequestProperty);
            if (updateAlignment)
            {
                HorizontalOptions = LayoutOptions.Center;
                VerticalOptions = LayoutOptions.Fill;
            }
        }
        else
        {
            HeightRequest = thickness;
            ClearValue(WidthRequestProperty);
            if (updateAlignment)
            {
                HorizontalOptions = LayoutOptions.Fill;
                VerticalOptions = LayoutOptions.Center;
            }
        }
    }
}
