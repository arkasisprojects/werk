using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Typography;

/// <summary>
/// Circular user or entity avatar rendering an <see cref="ImageSource"/> with automatic fallback to toned initials.
/// Frequently placed in <see cref="Layout.WkListRow"/> leading slots.
/// </summary>
public sealed partial class WkAvatar : Border
{
    private const double SmallSize = 32.0;
    private const double MediumSize = 40.0;
    private const double LargeSize = 56.0;

    private readonly Image _image;
    private readonly WkLabel _initialsLabel;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkAvatar"/> class.
    /// </summary>
    public WkAvatar()
    {
        StrokeThickness = ControlSizes.StrokeNone;
        Stroke = Brush.Transparent;
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) };
        this.Padding(0).Start().CenterVertical();

        Content = new Grid
        {
            Children =
            {
                new Image { Aspect = Aspect.AspectFill }
                    .IsVisible(false)
                    .Assign(out _image),
                new WkLabel
                {
                    FontAutoScalingEnabled = false,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation,
                }
                    .Padding(Spacings.Space25, 0.0)
                    .Center()
                    .Assign(out _initialsLabel),
            },
        };

        ApplySize();
        ApplyTone();
        UpdateAccessibility();
    }

    /// <summary>
    /// Gets or sets the fallback initials displayed when <see cref="ImageSource"/> is <see langword="null"/>.
    /// </summary>
    /// <remarks>
    /// Leading and trailing whitespace is trimmed before rendering. The value is also combined into the avatar's accessibility description.
    /// </remarks>
    [BindableProperty]
    public partial string Initials { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an optional image rendered inside the circular frame.
    /// </summary>
    /// <remarks>
    /// When non-null, the image is shown and <see cref="Initials"/> is hidden.
    /// </remarks>
    [BindableProperty]
    public partial ImageSource? ImageSource { get; set; }

    /// <summary>
    /// Gets or sets the diameter preset and matching initials typography scale.
    /// </summary>
    /// <remarks>
    /// Uses <c>32</c>, <c>40</c>, and <c>56</c> device-independent units for <see cref="WkSize.Small"/>, <see cref="WkSize.Medium"/>, and <see cref="WkSize.Large"/>, respectively.
    /// </remarks>
    [BindableProperty]
    public partial WkSize Size { get; set; } = WkSize.Medium;

    /// <summary>
    /// Gets or sets the semantic tone resolving the background container and initials foreground colors while enabled.
    /// </summary>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Primary;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Initials):
                _initialsLabel.Text = (Initials ?? string.Empty).Trim();
                UpdateAccessibility();
                break;
            case nameof(ImageSource):
                _image.Source = ImageSource;
                _image.IsVisible = ImageSource is not null;
                _initialsLabel.IsVisible = ImageSource is null;
                UpdateAccessibility();
                break;
            case nameof(Size):
                ApplySize();
                break;
            case nameof(Tone):
            case nameof(IsEnabled):
                ApplyTone();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private void ApplySize()
    {
        double dimension = Size switch
        {
            WkSize.Small => SmallSize,
            WkSize.Large => LargeSize,
            _ => MediumSize,
        };

        WidthRequest = dimension;
        HeightRequest = dimension;
        _initialsLabel.Variant = Size switch
        {
            WkSize.Small => WkLabelVariant.LabelSmall,
            WkSize.Large => WkLabelVariant.TitleLarge,
            _ => WkLabelVariant.LabelLarge,
        };
    }

    private void ApplyTone()
    {
        (_, string containerKey, string onContainerKey) = WkToneResources.Resolve(Tone);
        SetDynamicResource(
            BackgroundColorProperty,
            IsEnabled ? containerKey : ColorKeys.OnSurfaceDisabledContainer
        );
        _initialsLabel.CustomColorKey = IsEnabled ? onContainerKey : ColorKeys.OnSurfaceDisabled;
        _image.Opacity = IsEnabled ? 1.0 : StateOpacities.DisabledContent;
    }

    private void UpdateAccessibility()
    {
        string? description = WkAccessibility.JoinParts(
            SemanticProperties.GetDescription(this),
            Initials
        );
        if (ImageSource is not null)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                WkAccessibility.SetDecorative(_image);
            }
            else
            {
                WkAccessibility.ClearDecorative(_image);
                AutomationProperties.SetIsInAccessibleTree(_image, true);
                WkAccessibility.ForwardSemantics(this, _image, fallbackDescription: Initials);
            }
        }
        else
        {
            WkAccessibility.SetDecorative(_image);
            WkAccessibility.ForwardSemantics(this, _initialsLabel, fallbackDescription: Initials);
        }
    }
}
