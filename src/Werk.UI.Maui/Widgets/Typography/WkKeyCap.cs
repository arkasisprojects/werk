using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Typography;

/// <summary>
/// Compact keyboard shortcut keycap display (for example <c>Ctrl+K</c> or <c>Esc</c>) split on <see cref="Separator"/> into individually framed key badges.
/// Useful inside menus, tooltips, and <see cref="Overlays.WkCommandPalette"/> rows.
/// </summary>
public sealed partial class WkKeyCap : ContentView
{
    private readonly HorizontalStackLayout _row = new()
    {
        Spacing = Spacings.Space50,
        VerticalOptions = LayoutOptions.Center,
        HorizontalOptions = LayoutOptions.Start,
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="WkKeyCap"/> class.
    /// </summary>
    public WkKeyCap()
    {
        Content = _row;
        Rebuild();
    }

    /// <summary>
    /// Gets or sets the shortcut text split on <see cref="Separator"/> into framed key badges.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/> or whitespace, the control hides itself by setting <see cref="VisualElement.IsVisible"/> to <see langword="false"/>.
    /// </remarks>
    [BindableProperty]
    public partial string Keys { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the delimiter used to split <see cref="Keys"/> and rendered between adjacent key caps.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>"+"</c>. Empty values fall back to <c>"+"</c>.
    /// </remarks>
    [BindableProperty]
    public partial string Separator { get; set; } = "+";

    /// <summary>
    /// Gets or sets the size preset controlling key cap typography, padding, and minimum width.
    /// </summary>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Small;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName is nameof(Keys) or nameof(Separator) or nameof(Size) or nameof(IsEnabled))
        {
            Rebuild();
        }
    }

    private void Rebuild()
    {
        _row.Children.Clear();
        if (string.IsNullOrWhiteSpace(Keys))
        {
            IsVisible = false;
            return;
        }

        IsVisible = true;
        string sep = string.IsNullOrEmpty(Separator) ? "+" : Separator;
        string[] parts = Keys.Split(
            sep,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );
        if (parts.Length == 0)
        {
            parts = [Keys.Trim()];
        }

        (WkLabelVariant variant, Thickness pad, double minW) = Size switch
        {
            WkSize.Large => (
                WkLabelVariant.LabelLarge,
                new Thickness(Spacings.Space125, Spacings.Space50),
                28.0
            ),
            WkSize.Medium => (
                WkLabelVariant.LabelMedium,
                new Thickness(Spacings.Space100, Spacings.Space50),
                24.0
            ),
            _ => (
                WkLabelVariant.LabelSmall,
                new Thickness(Spacings.Space75, Spacings.Space25),
                20.0
            ),
        };

        for (int i = 0; i < parts.Length; i++)
        {
            if (i > 0)
            {
                _row.Children.Add(
                    new WkLabel
                    {
                        Text = sep,
                        Variant = variant,
                        Tone = WkTone.Muted,
                        VerticalOptions = LayoutOptions.Center,
                        IsEnabled = IsEnabled,
                    }
                );
            }

            Border cap = new Border
            {
                MinimumWidthRequest = minW,
                StrokeThickness = ControlSizes.StrokeThin,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.ExtraSmall),
                },
                Padding = pad,
                Content = new WkLabel
                {
                    Text = parts[i],
                    Variant = variant,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    MaxLines = 1,
                    IsEnabled = IsEnabled,
                },
            }.DynamicResources(
                (BackgroundColorProperty, ColorKeys.SurfaceContainerHigh),
                (Border.StrokeProperty, ColorKeys.OutlineVariant)
            );
            _row.Children.Add(cap);
        }

        WkAccessibility.SetSemantics(this, Keys);
    }
}
