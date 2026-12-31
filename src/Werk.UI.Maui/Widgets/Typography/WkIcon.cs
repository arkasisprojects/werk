using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Typography;

/// <summary>
/// Material Symbols glyph image scaled by <see cref="WkSize"/> and colored by <see cref="WkTone"/> via <see cref="WkIconSource"/>.
/// Use <see cref="Buttons.WkIconButton"/> when the icon is tappable.
/// </summary>
public sealed partial class WkIcon : Image
{
    private readonly WkIconSource _source = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="WkIcon"/> class backed by a <see cref="WkIconSource"/>.
    /// </summary>
    public WkIcon()
    {
        Aspect = Aspect.AspectFit;
        Source = _source;
        ApplyMetrics();
        ApplyTone();
    }

    /// <summary>
    /// Gets or sets the Material Symbols Rounded glyph displayed by the icon.
    /// </summary>
    [BindableProperty]
    public partial string Glyph { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether to render <see cref="Glyph"/> using the filled Material Symbols Rounded font.
    /// </summary>
    [BindableProperty]
    public partial bool Filled { get; set; }

    /// <summary>
    /// Gets or sets the size preset controlling the underlying <see cref="WkIconSource.IconSize"/> and image width and height requests.
    /// </summary>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets the semantic tone resolving the foreground color resource key when <see cref="CustomColorKey"/> is not set.
    /// </summary>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Default;

    /// <summary>
    /// Gets or sets an optional dynamic color resource key overriding <see cref="Tone"/> while enabled.
    /// </summary>
    /// <remarks>
    /// Ignored while disabled, when <see cref="ColorKeys.OnSurfaceDisabled"/> is applied.
    /// </remarks>
    [BindableProperty]
    public partial string? CustomColorKey { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Glyph):
                _source.Glyph = Glyph ?? string.Empty;
                break;
            case nameof(Filled):
                _source.Filled = Filled;
                break;
            case nameof(Size):
                ApplyMetrics();
                break;
            case nameof(Tone):
            case nameof(CustomColorKey):
            case nameof(IsEnabled):
                ApplyTone();
                break;
        }
    }

    private void ApplyMetrics()
    {
        double dimension = Size switch
        {
            WkSize.Small => ControlSizes.IconSmall,
            WkSize.Large => ControlSizes.IconLarge,
            _ => ControlSizes.IconMedium,
        };

        _source.IconSize = Size;
        WidthRequest = dimension;
        HeightRequest = dimension;
    }

    private void ApplyTone()
    {
        _source.ColorKey =
            !IsEnabled ? ColorKeys.OnSurfaceDisabled
            : !string.IsNullOrEmpty(CustomColorKey) ? CustomColorKey
            : WkToneResources.Resolve(Tone).ForegroundKey;
    }
}
