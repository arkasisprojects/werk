using System.Globalization;
using CommunityToolkit.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Wrapper that anchors a <see cref="WkBadge"/> counter or dot over the top-end corner of any child element such as an icon button or avatar.
/// Use <see cref="WkBadge"/> directly when placing a badge inline beside text.
/// </summary>
[ContentProperty(nameof(BodyContent))]
public sealed partial class WkBadgeOverlay : ContentView
{
    private const double DotOffset = 2.0;
    private const double PillOffsetX = 6.0;
    private const double PillOffsetY = -6.0;

    private readonly ContentView _bodyHost = new();
    private readonly WkBadge _badge;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBadgeOverlay"/> class.
    /// </summary>
    public WkBadgeOverlay()
    {
        _badge = new WkBadge
        {
            Tone = WkTone.Error,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            InputTransparent = true,
            ZIndex = 1,
        };

        Content = new Grid
        {
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            Children = { _bodyHost, _badge },
        };

        UpdateBadge();
    }

    /// <summary>
    /// Gets or sets the host view over whose top-end corner the badge is anchored.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets explicit text displayed inside the overlaid badge.
    /// </summary>
    /// <remarks>
    /// Takes precedence over <see cref="Count"/> when non-empty, and is ignored when <see cref="IsDot"/> is <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? Text { get; set; }

    /// <summary>
    /// Gets or sets the numeric count formatted into the badge when <see cref="Text"/> is null or empty.
    /// </summary>
    /// <remarks>
    /// Values less than or equal to zero hide the badge unless <see cref="ShowZero"/> is <see langword="true"/>. Values exceeding <see cref="MaxCount"/> display as <c>{MaxCount}+</c>.
    /// </remarks>
    [BindableProperty]
    public partial int? Count { get; set; }

    /// <summary>
    /// Gets or sets the maximum count displayed before appending a <c>+</c> suffix.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>99</c>. Non-positive values fall back to <c>99</c>.
    /// </remarks>
    [BindableProperty]
    public partial int MaxCount { get; set; } = 99;

    /// <summary>
    /// Gets or sets a value indicating whether the overlaid badge renders as a status dot instead of text or a count.
    /// </summary>
    [BindableProperty]
    public partial bool IsDot { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether non-positive <see cref="Count"/> values remain visible.
    /// </summary>
    [BindableProperty]
    public partial bool ShowZero { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the overlaid badge is visible.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool IsBadgeVisible { get; set; } = true;

    /// <summary>
    /// Gets or sets the semantic color tone forwarded to the overlaid <see cref="WkBadge"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Error"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Error;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(BodyContent):
                _bodyHost.Content = BodyContent;
                break;
            case nameof(Text):
            case nameof(Count):
            case nameof(MaxCount):
            case nameof(IsDot):
            case nameof(ShowZero):
            case nameof(IsBadgeVisible):
            case nameof(Tone):
            case nameof(IsEnabled):
                UpdateBadge();
                break;
        }
    }

    private void UpdateBadge()
    {
        _badge.Tone = Tone;
        _badge.IsEnabled = IsEnabled;

        if (!IsBadgeVisible)
        {
            _badge.IsVisible = false;
            return;
        }

        if (IsDot)
        {
            _badge.IsDot = true;
            _badge.Text = null;
            _badge.TranslationX = DotOffset;
            _badge.TranslationY = -DotOffset;
            _badge.IsVisible = true;
            return;
        }

        string? resolvedText = Text;
        if (string.IsNullOrEmpty(resolvedText) && Count is { } count)
        {
            if (count <= 0 && !ShowZero)
            {
                _badge.IsVisible = false;
                return;
            }

            int cap = MaxCount > 0 ? MaxCount : 99;
            resolvedText =
                count > cap
                    ? $"{cap.ToString(CultureInfo.InvariantCulture)}+"
                    : count.ToString(CultureInfo.InvariantCulture);
        }

        if (string.IsNullOrEmpty(resolvedText))
        {
            _badge.IsVisible = false;
            return;
        }

        _badge.IsDot = false;
        _badge.Text = resolvedText;
        _badge.TranslationX = PillOffsetX;
        _badge.TranslationY = PillOffsetY;
        _badge.IsVisible = true;
    }
}
