using System.Threading;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Platform-stripped multi-line <see cref="Editor"/> without native underlines or borders.
/// Low-level primitive backing <see cref="Inputs.WkTextArea"/>; prefer <see cref="Inputs.WkTextArea"/> on feature pages.
/// </summary>
public sealed partial class WkBorderlessEditor : Editor
{
    private static int _handlerRegistered;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBorderlessEditor"/> class with theme typography and dynamic enabled-state colors.
    /// </summary>
    public WkBorderlessEditor()
    {
        FontAutoScalingEnabled = true;
        Theme.Typography.BodyMedium.ApplyTo(this);
        ApplyEnabledColors();
    }

    /// <summary>
    /// Registers the handler mapping that strips native borders and backgrounds from <see cref="WkBorderlessEditor"/> instances.
    /// </summary>
    /// <remarks>Safe to call multiple times; registration executes only once per process.</remarks>
    public static void RegisterHandler()
    {
        if (Interlocked.Exchange(ref _handlerRegistered, 1) != 0)
        {
            return;
        }

        EditorHandler.Mapper.AppendToMapping(nameof(WkBorderlessEditor), static (handler, view) =>
        {
            if (view is WkBorderlessEditor)
            {
                WkBorderlessInputPlatform.StripEditor(handler);
            }
        });
        EditorHandler.Mapper.AppendToMapping(nameof(IView.Background), static (handler, view) =>
        {
            if (view is WkBorderlessEditor)
            {
                WkBorderlessInputPlatform.StripEditor(handler);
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
