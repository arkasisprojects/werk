using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Typography;

/// <summary>
/// Horizontally overlapping stack of <see cref="WkAvatar"/> items with <c>Surface</c> cutout rings and a clickable <c>+N</c> overflow avatar when items exceed <see cref="MaxVisible"/>.
/// Use <see cref="WkAvatar"/> for a single standalone avatar.
/// </summary>
public sealed partial class WkAvatarGroup : ContentView
{
    private const double SmallSize = 32.0;
    private const double MediumSize = 40.0;
    private const double LargeSize = 56.0;
    private const double OverlapRatio = 0.28;

    private readonly HorizontalStackLayout _stack = new()
    {
        VerticalOptions = LayoutOptions.Center,
    };
    private readonly WkCollectionSubscription _itemsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkAvatarGroup"/> class.
    /// </summary>
    public WkAvatarGroup()
    {
        Content = _stack;
        _itemsSubscription = new(this, Rebuild);
        Rebuild();
    }

    /// <summary>
    /// Occurs when the <c>+N</c> overflow avatar is tapped while enabled.
    /// </summary>
    /// <remarks>
    /// The event argument specifies the number of hidden items not rendered individually.
    /// </remarks>
    public event EventHandler<int>? OverflowClicked;

    /// <summary>
    /// Gets or sets the avatar descriptors rendered in the overlapping stack.
    /// </summary>
    /// <remarks>
    /// Changes to observable collections trigger a rebuild of the displayed avatars.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkAvatarItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of individual avatars displayed before collapsing remaining items into a <c>+N</c> overflow avatar.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>4</c>. Values less than <c>1</c> are clamped to <c>1</c>.
    /// </remarks>
    [BindableProperty]
    public partial int MaxVisible { get; set; } = 4;

    /// <summary>
    /// Gets or sets the size preset forwarded to each rendered <see cref="WkAvatar"/> and used to compute overlap spacing.
    /// </summary>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                Rebuild();
                break;
            case nameof(MaxVisible):
            case nameof(Size):
            case nameof(IsEnabled):
                Rebuild();
                break;
        }
    }

    private static Border WrapWithCutoutRing(WkAvatar avatar, double dimension, int zIndex)
    {
        avatar.HorizontalOptions = LayoutOptions.Center;
        avatar.VerticalOptions = LayoutOptions.Center;
        double ringThickness = ControlSizes.StrokeThick;
        avatar.Margin = new Thickness(ringThickness);
        return new Border
        {
            WidthRequest = dimension + (ringThickness * 2.0),
            HeightRequest = dimension + (ringThickness * 2.0),
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            Padding = Thickness.Zero,
            ZIndex = zIndex,
            Content = avatar,
        }.DynamicResource(BackgroundColorProperty, ColorKeys.Surface);
    }

    private void Rebuild()
    {
        _stack.Children.Clear();
        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        double dimension = Size switch
        {
            WkSize.Small => SmallSize,
            WkSize.Large => LargeSize,
            _ => MediumSize,
        };
        _stack.Spacing = -(dimension * OverlapRatio);

        int maxVisible = MaxVisible > 0 ? MaxVisible : 1;
        bool hasOverflow = items.Count > maxVisible;
        int visibleCount = hasOverflow ? maxVisible : items.Count;

        for (int i = 0; i < visibleCount; i++)
        {
            WkAvatarItem item = items[i];
            WkAvatar avatar = new()
            {
                Initials = item.Initials,
                ImageSource = item.ImageSource,
                Tone = item.Tone,
                Size = Size,
                IsEnabled = IsEnabled,
            };
            if (!string.IsNullOrWhiteSpace(item.Name))
            {
                WkAccessibility.SetSemantics(avatar, item.Name);
            }

            _stack.Children.Add(WrapWithCutoutRing(avatar, dimension, zIndex: i));
        }

        if (hasOverflow)
        {
            int overflowCount = items.Count - visibleCount;
            string overflowLabel = WkUIStrings.Format(
                WkUIStrings.Current.MoreAvatarsFormat,
                overflowCount
            );
            WkAvatar overflowAvatar = new()
            {
                Initials = overflowLabel,
                Tone = WkTone.Muted,
                Size = Size,
                IsEnabled = IsEnabled,
            };
            Border ring = WrapWithCutoutRing(overflowAvatar, dimension, zIndex: visibleCount);
            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) =>
            {
                if (IsEnabled)
                {
                    OverflowClicked?.Invoke(this, overflowCount);
                }
            };
            ring.GestureRecognizers.Add(tap);
            WkAccessibility.SetSemantics(ring, overflowLabel);
            _stack.Children.Add(ring);
        }
    }
}
