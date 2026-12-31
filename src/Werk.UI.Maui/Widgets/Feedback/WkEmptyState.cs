using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Centered placeholder showing an icon, title, optional description, and call-to-action button when a list or view has no content.
/// Often paired with <see cref="WkStateView{TData}"/> for empty or error states.
/// </summary>
public sealed partial class WkEmptyState : ContentView
{
    private const double IconContainerSize = 64.0;
    private const double DescriptionMaxWidth = 360.0;

    private readonly WkIcon _icon;
    private readonly Border _iconBadge;
    private readonly WkLabel _titleLabel;
    private readonly WkLabel _descriptionLabel;
    private readonly WkButton _actionButton;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkEmptyState"/> class.
    /// </summary>
    public WkEmptyState()
    {
        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space150,
            Children =
            {
                new Border
                {
                    StrokeThickness = ControlSizes.StrokeThin,
                    StrokeShape = new RoundRectangle
                    {
                        CornerRadius = new CornerRadius(CornerRadii.Medium),
                    },
                    Content = new WkIcon
                    {
                        Glyph = MaterialGlyphs.Inbox,
                        Size = WkSize.Large,
                        Tone = WkTone.Muted,
                    }
                        .Center()
                        .Assign(out _icon),
                }
                    .Size(IconContainerSize)
                    .CenterHorizontal()
                    .Assign(out _iconBadge),
                new WkLabel
                {
                    Variant = WkLabelVariant.TitleLarge,
                    HorizontalTextAlignment = TextAlignment.Center,
                }
                    .CenterHorizontal()
                    .IsVisible(false)
                    .Assign(out _titleLabel),
                new WkLabel
                {
                    Variant = WkLabelVariant.BodyMedium,
                    Tone = WkTone.Muted,
                    HorizontalTextAlignment = TextAlignment.Center,
                    MaximumWidthRequest = DescriptionMaxWidth,
                }
                    .CenterHorizontal()
                    .IsVisible(false)
                    .Assign(out _descriptionLabel),
                new WkButton { Variant = WkButtonVariant.Secondary }
                    .Margins(top: Spacings.Space100)
                    .CenterHorizontal()
                    .IsVisible(false)
                    .Assign(out _actionButton),
            },
        }
            .Padding(Spacings.Space300)
            .Center();

        _actionButton.Clicked += (_, _) => ActionClicked?.Invoke(this, EventArgs.Empty);
        WkAccessibility.SetDecorative(_icon);
        ApplyTone();
    }

    /// <summary>
    /// Occurs when the optional call-to-action button is clicked.
    /// </summary>
    public event EventHandler? ActionClicked;

    /// <summary>
    /// Gets or sets the glyph displayed inside the rounded icon badge.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="MaterialGlyphs.Inbox"/>. Setting null or empty hides the icon badge container.
    /// </remarks>
    [BindableProperty]
    public partial string Glyph { get; set; } = MaterialGlyphs.Inbox;

    /// <summary>
    /// Gets or sets the heading displayed below the icon badge.
    /// </summary>
    [BindableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional supporting description displayed below <see cref="Title"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Description { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone applied to the icon badge background and glyph.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Muted"/>. Both <see cref="WkTone.Default"/> and <see cref="WkTone.Muted"/> use neutral surface styling.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Muted;

    /// <summary>
    /// Gets or sets the label for the optional call-to-action button.
    /// </summary>
    /// <remarks>
    /// The button is hidden when null or whitespace.
    /// </remarks>
    [BindableProperty]
    public partial string? ActionText { get; set; }

    /// <summary>
    /// Gets or sets the command bound to the call-to-action button.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ActionCommand { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="ActionCommand"/>.
    /// </summary>
    [BindableProperty]
    public partial object? ActionCommandParameter { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Glyph):
            {
                string glyph = Glyph ?? string.Empty;
                _icon.Glyph = glyph;
                bool hasGlyph = !string.IsNullOrEmpty(glyph);
                _icon.IsVisible = hasGlyph;
                _iconBadge.IsVisible = hasGlyph;
                break;
            }
            case nameof(Title):
                _titleLabel.Text = Title ?? string.Empty;
                _titleLabel.IsVisible = !string.IsNullOrWhiteSpace(Title);
                break;
            case nameof(Description):
                _descriptionLabel.Text = Description ?? string.Empty;
                _descriptionLabel.IsVisible = !string.IsNullOrWhiteSpace(Description);
                break;
            case nameof(Tone):
                ApplyTone();
                break;
            case nameof(ActionText):
            case nameof(ActionCommand):
            case nameof(ActionCommandParameter):
                _actionButton.Text = ActionText ?? string.Empty;
                _actionButton.Command = ActionCommand;
                _actionButton.CommandParameter = ActionCommandParameter;
                _actionButton.IsVisible = !string.IsNullOrWhiteSpace(ActionText);
                break;
            case nameof(IsEnabled):
                ApplyTone();
                _icon.IsEnabled = IsEnabled;
                _titleLabel.IsEnabled = IsEnabled;
                _descriptionLabel.IsEnabled = IsEnabled;
                _actionButton.IsEnabled = IsEnabled;
                break;
        }
    }

    private void ApplyTone()
    {
        if (!IsEnabled)
        {
            WkToneResources.SetDynamicBackground(_iconBadge, ColorKeys.OnSurfaceDisabledSubtle);
            WkToneResources.SetDynamicStroke(_iconBadge, ColorKeys.OutlineDisabled);
            _icon.CustomColorKey = ColorKeys.OnSurfaceDisabled;
            return;
        }

        if (Tone is WkTone.Default or WkTone.Muted)
        {
            WkToneResources.SetDynamicBackground(_iconBadge, ColorKeys.SurfaceContainer);
            WkToneResources.SetDynamicStroke(_iconBadge, ColorKeys.OutlineVariant);
            _icon.CustomColorKey = ColorKeys.OnSurfaceVariant;
            return;
        }

        (_, string containerKey, string onContainerKey) = WkToneResources.Resolve(Tone);
        WkToneResources.SetDynamicBackground(_iconBadge, containerKey);
        WkToneResources.SetDynamicStroke(_iconBadge, ColorKeys.OutlineVariant);
        _icon.CustomColorKey = onContainerKey;
    }
}
