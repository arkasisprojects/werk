using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Compact form-level error summary card listing <see cref="WkValidationError"/> entries with tap-to-focus links; hides automatically when empty.
/// Use <see cref="WkBanner"/> for general inline page notices.
/// </summary>
public sealed partial class WkValidationSummary : ContentView
{
    private const double BulletDotSize = 5.0;

    private readonly Border _card;
    private readonly WkIcon _headerIcon;
    private readonly WkLabel _titleLabel;
    private readonly VerticalStackLayout _errorsStack = new() { Spacing = Spacings.Space50 };
    private readonly WkCollectionSubscription _errorsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkValidationSummary"/> class.
    /// </summary>
    public WkValidationSummary()
    {
        _headerIcon = new WkIcon { Glyph = MaterialGlyphs.Error, Size = WkSize.Small };
        _titleLabel = new WkLabel
        {
            Text = Title ?? WkUIStrings.Current.ValidationSummaryTitle,
            Variant = WkLabelVariant.LabelLarge,
        };

        _card = new Border
        {
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = new Thickness(Spacings.Space200, Spacings.Space150),
            IsVisible = false,
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space75,
                Children =
                {
                    new HorizontalStackLayout
                    {
                        Spacing = Spacings.Space100,
                        VerticalOptions = LayoutOptions.Center,
                        Children = { _headerIcon.CenterVertical(), _titleLabel.CenterVertical() },
                    },
                    _errorsStack,
                },
            },
        };
        Content = _card;

        _errorsSubscription = new(this, Rebuild);
        Rebuild();
    }

    /// <summary>
    /// Occurs when the user selects a validation error row while enabled.
    /// </summary>
    /// <remarks>
    /// Raised immediately before attempting to focus <see cref="WkValidationError.TargetView"/> when non-null.
    /// </remarks>
    public event EventHandler<WkValidationError>? ErrorSelected;

    /// <summary>
    /// Gets or sets the header text displayed above the error list.
    /// </summary>
    /// <remarks>
    /// Falls back to the localized default validation summary title when <see langword="null"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the collection of validation errors rendered inside the card.
    /// </summary>
    /// <remarks>
    /// Rebuilds the list when replaced or when the underlying collection raises change notifications. Null entries are skipped, and the card hides automatically when no non-null errors remain.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkValidationError>? Errors { get; set; }

    /// <summary>
    /// Gets or sets the semantic tone applied to the summary card border, background, icon, and text.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Error"/>. Uses the warning glyph for <see cref="WkTone.Warning"/> and the error glyph for all other tones.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Error;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Title):
                _titleLabel.Text = Title ?? WkUIStrings.Current.ValidationSummaryTitle;
                break;
            case nameof(Errors):
                _errorsSubscription.Set(Errors);
                Rebuild();
                break;
            case nameof(Tone):
            case nameof(IsEnabled):
                Rebuild();
                break;
        }
    }

    private void Rebuild()
    {
        _errorsStack.Children.Clear();
        if (Errors is not { Count: > 0 } errors)
        {
            _card.IsVisible = false;
            return;
        }

        (string fgKey, string containerKey, string onContainerKey) = WkToneResources.Resolve(Tone);
        string textKey = IsEnabled ? onContainerKey : ColorKeys.OnSurfaceDisabled;
        string accentKey = IsEnabled ? fgKey : ColorKeys.OutlineDisabled;

        WkToneResources.SetDynamicBackground(
            _card,
            IsEnabled ? containerKey : ColorKeys.OnSurfaceDisabledContainer
        );
        WkToneResources.SetDynamicStroke(_card, accentKey, ControlSizes.StrokeThin);
        _headerIcon.Glyph = Tone == WkTone.Warning ? MaterialGlyphs.Warning : MaterialGlyphs.Error;
        _headerIcon.CustomColorKey = textKey;
        _titleLabel.CustomColorKey = textKey;

        for (int i = 0; i < errors.Count; i++)
        {
            if (errors[i] is not { } error)
            {
                continue;
            }

            _errorsStack.Children.Add(BuildErrorRow(error, textKey));
        }

        _card.IsVisible = _errorsStack.Children.Count > 0;
    }

    private Border BuildErrorRow(WkValidationError error, string textKey)
    {
        string display = string.IsNullOrWhiteSpace(error.FieldName)
            ? error.Message
            : $"{error.FieldName}: {error.Message}";

        Border dot = new()
        {
            WidthRequest = BulletDotSize,
            HeightRequest = BulletDotSize,
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Full) },
            InputTransparent = true,
        };
        WkToneResources.SetDynamicBackground(dot, textKey);

        WkLabel label = new()
        {
            Text = display,
            Variant = WkLabelVariant.BodySmall,
            CustomColorKey = textKey,
            InputTransparent = true,
        };

        Grid content = new()
        {
            ColumnSpacing = Spacings.Space100,
            Padding = new Thickness(Spacings.Space75, Spacings.Space50),
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Star),
            Children = { dot.CenterVertical().Column(0), label.CenterVertical().Column(1) },
        };

        return WkToneResources.CreateHoverSurface(
            content,
            () =>
            {
                ErrorSelected?.Invoke(this, error);
                if (error.TargetView is { } target)
                {
                    _ = target.Focus();
                }
            },
            isInteractive: IsEnabled,
            rippleColorKey: textKey,
            semanticsDescription: display
        );
    }
}
