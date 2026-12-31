using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Typography;

/// <summary>
/// Themed Material Symbols <see cref="FontImageSource"/> driven by <see cref="WkSize"/>, <see cref="WkTone"/>, and <see cref="Filled"/>.
/// Powers <see cref="WkIcon"/> and button icon properties such as <see cref="Buttons.WkButton"/> and <see cref="Buttons.WkFab"/>.
/// </summary>
public sealed partial class WkIconSource : FontImageSource
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WkIconSource"/> class with font auto-scaling disabled and default font family, size, and color applied.
    /// </summary>
    public WkIconSource()
    {
        FontAutoScalingEnabled = false;
        UpdateFontFamily();
        UpdateSize();
        UpdateColor();
    }

    /// <summary>
    /// Gets or sets a value indicating whether to use the filled Material Symbols Rounded font family instead of the regular rounded family.
    /// </summary>
    [BindableProperty]
    public partial bool Filled { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone resolving the glyph color resource key when <see cref="ColorKey"/> is <see langword="null"/> or empty.
    /// </summary>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Default;

    /// <summary>
    /// Gets or sets an optional dynamic color resource key overriding <see cref="Tone"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ColorKey { get; set; }

    /// <summary>
    /// Gets or sets the size preset mapped to <see cref="FontImageSource.Size"/> using <see cref="ControlSizes"/> icon tokens.
    /// </summary>
    [BindableProperty]
    public partial WkSize IconSize { get; set; } = WkSize.Medium;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Filled):
                UpdateFontFamily();
                break;
            case nameof(Tone):
            case nameof(ColorKey):
                UpdateColor();
                break;
            case nameof(IconSize):
                UpdateSize();
                break;
        }
    }

    private void UpdateFontFamily()
    {
        FontFamily = Filled
            ? FontNames.MaterialSymbolsRoundedFilled
            : FontNames.MaterialSymbolsRounded;
    }

    private void UpdateSize()
    {
        Size = IconSize switch
        {
            WkSize.Small => ControlSizes.IconSmall,
            WkSize.Large => ControlSizes.IconLarge,
            _ => ControlSizes.IconMedium,
        };
    }

    private void UpdateColor()
    {
        string effectiveKey = !string.IsNullOrEmpty(ColorKey)
            ? ColorKey
            : WkToneResources.Resolve(Tone).ForegroundKey;
        WkToneResources.TrackFontImageSource(this, effectiveKey);
    }
}
