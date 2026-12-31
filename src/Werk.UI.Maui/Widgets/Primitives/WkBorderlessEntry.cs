using System.Threading;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Platform-stripped single-line <see cref="Entry"/> without native underlines or borders.
/// Low-level primitive backing <see cref="Inputs.WkTextField"/>, <see cref="Inputs.WkNumericField"/>, <see cref="Inputs.WkSearchField"/>, and <see cref="Inputs.WkComboBox"/>; prefer those higher-level fields on feature pages.
/// </summary>
public sealed partial class WkBorderlessEntry : Entry
{
    private static int _handlerRegistered;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBorderlessEntry"/> class with theme typography and dynamic enabled-state colors.
    /// </summary>
    public WkBorderlessEntry()
    {
        FontAutoScalingEnabled = true;
        Theme.Typography.BodyMedium.ApplyTo(this);
        ApplyEnabledColors();
    }

    /// <summary>
    /// Registers the handler mapping that strips native borders and backgrounds from <see cref="WkBorderlessEntry"/> instances.
    /// </summary>
    /// <remarks>Safe to call multiple times; registration executes only once per process.</remarks>
    public static void RegisterHandler()
    {
        if (Interlocked.Exchange(ref _handlerRegistered, 1) != 0)
        {
            return;
        }

        EntryHandler.Mapper.AppendToMapping(nameof(WkBorderlessEntry), static (handler, view) =>
        {
            if (view is WkBorderlessEntry)
            {
                WkBorderlessInputPlatform.StripEntry(handler);
            }
        });
        EntryHandler.Mapper.AppendToMapping(nameof(IView.Background), static (handler, view) =>
        {
            if (view is WkBorderlessEntry)
            {
                WkBorderlessInputPlatform.StripEntry(handler);
            }
        });
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(IsEnabled))
        {
            ApplyEnabledColors();
        }
    }

    private void ApplyEnabledColors()
    {
        SetDynamicResource(
            TextColorProperty,
            IsEnabled ? ColorKeys.OnSurface : ColorKeys.OnSurfaceDisabled
        );
        SetDynamicResource(
            PlaceholderColorProperty,
            IsEnabled ? ColorKeys.OnSurfaceVariant : ColorKeys.OnSurfaceDisabled
        );
    }
}
