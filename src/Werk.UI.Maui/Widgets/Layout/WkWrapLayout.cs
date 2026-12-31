using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Layouts;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Horizontal wrapping layout with explicit <see cref="HorizontalSpacing"/> and <see cref="VerticalSpacing"/> tokens between children.
/// Useful for filter tag rows, badge groups, and dynamic button bars where MAUI <see cref="FlexLayout"/> lacks native gap spacing.
/// </summary>
public sealed partial class WkWrapLayout : Microsoft.Maui.Controls.Layout
{
    /// <summary>
    /// Gets or sets the horizontal gap, in device-independent units, between adjacent children on the same row.
    /// </summary>
    /// <remarks>Defaults to <see cref="Spacings.Space100"/>.</remarks>
    [BindableProperty]
    public partial double HorizontalSpacing { get; set; } = Spacings.Space100;

    /// <summary>
    /// Gets or sets the vertical gap, in device-independent units, between wrapped rows.
    /// </summary>
    /// <remarks>Defaults to <see cref="Spacings.Space100"/>.</remarks>
    [BindableProperty]
    public partial double VerticalSpacing { get; set; } = Spacings.Space100;

    /// <inheritdoc />
    protected override ILayoutManager CreateLayoutManager()
    {
        return new WrapLayoutManager(this);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName is nameof(HorizontalSpacing) or nameof(VerticalSpacing) or nameof(Padding))
        {
            InvalidateMeasure();
        }
    }
}
