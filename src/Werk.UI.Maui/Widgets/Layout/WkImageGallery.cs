using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Responsive thumbnail grid that opens tapped images inside an embedded <see cref="WkImageViewer"/> lightbox with previous/next navigation.
/// </summary>
public sealed partial class WkImageGallery : ContentView
{
    private const double DefaultTileHeight = 140.0;

    private readonly WkResponsiveGrid _grid;
    private readonly WkImageViewer _viewer;
    private readonly WkCollectionSubscription _imagesSubscription;
    private int _activeIndex = -1;

    /// <summary>
    /// Initializes a new instance of <see cref="WkImageGallery"/>.
    /// </summary>
    public WkImageGallery()
    {
        _grid = new WkResponsiveGrid
        {
            CompactColumns = 2,
            MediumColumns = 3,
            ExpandedColumns = 4,
            ColumnSpacing = Spacings.Space100,
            RowSpacing = Spacings.Space100,
        };

        _viewer = new WkImageViewer { ShowNavigation = true };
        _viewer.PreviousRequested += (_, _) => StepLightbox(-1);
        _viewer.NextRequested += (_, _) => StepLightbox(1);

        Content = new Grid { Children = { _grid, _viewer } };
        _imagesSubscription = new(this, Rebuild);
    }

    /// <summary>
    /// Occurs when an image is opened in the lightbox viewer, supplying its zero-based index in <see cref="Images"/>.
    /// </summary>
    public event EventHandler<int>? ImageOpened;

    /// <summary>
    /// Gets or sets the collection of images rendered as thumbnail tiles.
    /// </summary>
    [BindableProperty]
    public partial IReadOnlyList<WkGalleryImage>? Images { get; set; }

    /// <summary>
    /// Gets or sets the height of each thumbnail image tile in device-independent units. Defaults to <c>140.0</c>.
    /// </summary>
    /// <remarks>Non-finite values or values less than or equal to <c>40.0</c> fall back to <c>140.0</c>.</remarks>
    [BindableProperty]
    public partial double TileHeight { get; set; } = DefaultTileHeight;

    /// <summary>
    /// Opens the lightbox viewer at the specified zero-based image index and raises <see cref="ImageOpened"/>.
    /// </summary>
    /// <param name="index">Zero-based index into <see cref="Images"/>.</param>
    /// <remarks>Does nothing if <see cref="Images"/> is <see langword="null"/> or empty, or if <paramref name="index"/> is out of range.</remarks>
    public void OpenAt(int index)
    {
        if (Images is not { Count: > 0 } images || index < 0 || index >= images.Count)
        {
            return;
        }

        _activeIndex = index;
        WkGalleryImage item = images[index];
        _viewer.CanGoPrevious = index > 0;
        _viewer.CanGoNext = index < images.Count - 1;
        _viewer.Open(item.Source, item.Title, item.Caption);
        ImageOpened?.Invoke(this, index);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Images):
                _imagesSubscription.Set(Images);
                Rebuild();
                break;
            case nameof(TileHeight):
            case nameof(IsEnabled):
                Rebuild();
                break;
        }
    }

    private void StepLightbox(int delta)
    {
        if (Images is not { Count: > 0 } images || _activeIndex < 0)
        {
            return;
        }

        int next = _activeIndex + delta;
        if (next >= 0 && next < images.Count)
        {
            OpenAt(next);
        }
    }

    private void Rebuild()
    {
        _grid.Items.Clear();
        if (Images is not { Count: > 0 } images)
        {
            return;
        }

        double height =
            double.IsFinite(TileHeight) && TileHeight > 40.0 ? TileHeight : DefaultTileHeight;

        for (int i = 0; i < images.Count; i++)
        {
            int capturedIndex = i;
            WkGalleryImage item = images[i];
            VerticalStackLayout tileBody = new() { Spacing = 0.0 };
            tileBody.Children.Add(
                new Image
                {
                    Source = item.Source,
                    Aspect = Aspect.AspectFill,
                    HeightRequest = height,
                }
            );
            if (!string.IsNullOrWhiteSpace(item.Title))
            {
                tileBody.Children.Add(
                    new WkLabel
                    {
                        Text = item.Title,
                        Variant = WkLabelVariant.LabelMedium,
                        MaxLines = 1,
                        LineBreakMode = LineBreakMode.TailTruncation,
                        Margin = new Thickness(Spacings.Space100, Spacings.Space75),
                    }
                );
            }

            Border tile = new Border
            {
                StrokeThickness = ControlSizes.StrokeThin,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Medium),
                },
                Padding = Thickness.Zero,
                Content = tileBody,
            }.DynamicResources(
                (BackgroundColorProperty, ColorKeys.SurfaceContainerLow),
                (Border.StrokeProperty, ColorKeys.OutlineVariant)
            );
            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) =>
            {
                if (IsEnabled)
                {
                    OpenAt(capturedIndex);
                }
            };
            tile.GestureRecognizers.Add(tap);
            WkAccessibility.SetSemantics(tile, item.Title ?? item.Caption);
            _grid.Items.Add(tile);
        }
    }
}
