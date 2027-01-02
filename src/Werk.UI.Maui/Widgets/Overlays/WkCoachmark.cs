using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Full-container spotlight walkthrough overlay dimming the background around each <see cref="WkCoachmarkStep.Target"/> while presenting a stepped callout card with Skip, Back, Next, and Finish actions.
/// </summary>
public sealed partial class WkCoachmark : Grid
{
    private const double CalloutMaxWidth = 340.0;
    private const float SpotlightPadding = 6f;

    private readonly OverlayDrawable _drawable = new();
    private readonly GraphicsView _scrimCanvas;
    private readonly Border _calloutCard;
    private readonly WkLabel _progressLabel;
    private readonly WkLabel _titleLabel;
    private readonly WkLabel _descriptionLabel;
    private readonly WkButton _skipButton;
    private readonly WkButton _backButton;
    private readonly WkButton _nextButton;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCoachmark"/> class.
    /// </summary>
    public WkCoachmark()
    {
        _scrimCanvas = new GraphicsView { Drawable = _drawable }.Fill();
        TapGestureRecognizer dismissTap = new();
        dismissTap.Tapped += (_, _) => { };
        _scrimCanvas.GestureRecognizers.Add(dismissTap);

        _progressLabel = new WkLabel { Variant = WkLabelVariant.LabelSmall, Tone = WkTone.Muted };
        _titleLabel = new WkLabel { Variant = WkLabelVariant.TitleMedium };
        _descriptionLabel = new WkLabel
        {
            Variant = WkLabelVariant.BodyMedium,
            Tone = WkTone.Muted,
        };

        _skipButton = new WkButton
        {
            Text = WkUIStrings.Current.Skip,
            Variant = WkButtonVariant.Ghost,
            Size = WkSize.Small,
        };
        _skipButton.Clicked += (_, _) => FinishTour(skipped: true);

        _backButton = new WkButton
        {
            Text = WkUIStrings.Current.Back,
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        _backButton.Clicked += (_, _) =>
        {
            if (CurrentIndex > 0)
            {
                CurrentIndex--;
            }
        };

        _nextButton = new WkButton
        {
            Text = WkUIStrings.Current.Next,
            Variant = WkButtonVariant.Primary,
            Size = WkSize.Small,
        };
        _nextButton.Clicked += (_, _) => Advance();

        Grid footer = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Star,
                GridLength.Auto
            ),
            Children =
            {
                _skipButton.Column(0),
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space100,
                    HorizontalOptions = LayoutOptions.End,
                    Children = { _backButton, _nextButton },
                }.Column(2),
            },
        };

        _calloutCard = new Border
        {
            MaximumWidthRequest = CalloutMaxWidth,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(
                Spacings.Space200,
                Spacings.Space200,
                Spacings.Space200,
                Spacings.Space300
            ),
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Large) },
            Padding = new Thickness(Spacings.Space250),
            Content = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children = { _progressLabel, _titleLabel, _descriptionLabel, footer },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerHigh),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        WkElevation.SetLevel(_calloutCard, 3);

        Children.Add(_scrimCanvas);
        Children.Add(_calloutCard);

        IsVisible = false;
        InputTransparent = true;
        ZIndex = 100;

        WkToneResources.TrackThemeChanged(this, static el => ((WkCoachmark)el).UpdateColors());
        HandlerChanged += (_, _) => UpdateColors();
        SizeChanged += (_, _) => RefreshSpotlight();
        UpdateColors();
    }

    /// <summary>
    /// Occurs when <see cref="CurrentIndex"/> or <see cref="Steps"/> changes while the coachmark overlay is open.
    /// </summary>
    public event EventHandler<int>? StepChanged;

    /// <summary>
    /// Occurs when the user completes the final step and dismisses the tour via the Finish button.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Occurs when the user dismisses the tour early via the Skip button.
    /// </summary>
    public event EventHandler? Skipped;

    /// <summary>
    /// Gets or sets the ordered sequence of walkthrough steps to display.
    /// </summary>
    /// <remarks>
    /// If this collection is <see langword="null"/> or empty when the overlay opens or renders, <see cref="IsOpen"/> is set back to <see langword="false"/>.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkCoachmarkStep>? Steps { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the active step in <see cref="Steps"/>.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default. Resets to <c>0</c> whenever <see cref="IsOpen"/> transitions to <see langword="true"/>, and is clamped to valid bounds during rendering.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int CurrentIndex { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the coachmark overlay is visible and interactive.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BindingMode.TwoWay"/> by default.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(IsOpen):
                IsVisible = IsOpen;
                InputTransparent = !IsOpen;
                if (IsOpen)
                {
                    CurrentIndex = 0;
                    RenderStep();
                }

                break;
            case nameof(Steps):
            case nameof(CurrentIndex):
                if (IsOpen)
                {
                    RenderStep();
                    StepChanged?.Invoke(this, CurrentIndex);
                }

                break;
        }
    }

    private RectF? ResolveTargetRect(VisualElement? target)
    {
        if (target is null || target.Width <= 0.0 || target.Height <= 0.0 || !target.IsLoaded)
        {
            return null;
        }

        double targetX = 0.0;
        double targetY = 0.0;
        Element? cursor = target;
        while (cursor is VisualElement visual && !ReferenceEquals(visual, this))
        {
            targetX += visual.X + visual.TranslationX;
            targetY += visual.Y + visual.TranslationY;
            if (visual is ScrollView scroll)
            {
                targetX -= scroll.ScrollX;
                targetY -= scroll.ScrollY;
            }

            if (visual.Parent is Grid parentGrid && ReferenceEquals(parentGrid, Parent))
            {
                break;
            }

            cursor = visual.Parent;
        }

        return new RectF(
            (float)targetX - SpotlightPadding,
            (float)targetY - SpotlightPadding,
            (float)target.Width + (SpotlightPadding * 2f),
            (float)target.Height + (SpotlightPadding * 2f)
        );
    }

    private void Advance()
    {
        if (Steps is not { Count: > 0 } steps)
        {
            FinishTour(skipped: false);
            return;
        }

        if (CurrentIndex + 1 < steps.Count)
        {
            CurrentIndex++;
        }
        else
        {
            FinishTour(skipped: false);
        }
    }

    private void FinishTour(bool skipped)
    {
        IsOpen = false;
        if (skipped)
        {
            Skipped?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Completed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void RenderStep()
    {
        if (Steps is not { Count: > 0 } steps)
        {
            IsOpen = false;
            return;
        }

        int idx = Math.Clamp(CurrentIndex, 0, steps.Count - 1);
        WkCoachmarkStep step = steps[idx];
        _progressLabel.Text = WkUIStrings.Format(
            WkUIStrings.Current.StepProgressFormat,
            idx + 1,
            steps.Count
        );
        _titleLabel.Text = step.Title;
        _descriptionLabel.Text = step.Description;
        _backButton.IsVisible = idx > 0;
        _nextButton.Text =
            idx + 1 >= steps.Count ? WkUIStrings.Current.Finish : WkUIStrings.Current.Next;

        RefreshSpotlight();
    }

    private void RefreshSpotlight()
    {
        if (!IsOpen || Steps is not { Count: > 0 } steps)
        {
            _drawable.SpotlightRect = null;
            _scrimCanvas.Invalidate();
            return;
        }

        int idx = Math.Clamp(CurrentIndex, 0, steps.Count - 1);
        _drawable.SpotlightRect = ResolveTargetRect(steps[idx].Target);
        _calloutCard.VerticalOptions =
            _drawable.SpotlightRect is { } rect && Height > 0.0
                ? rect.Center.Y > Height * 0.55
                    ? LayoutOptions.Start
                    : LayoutOptions.End
                : LayoutOptions.Center;

        _scrimCanvas.Invalidate();
    }

    private void UpdateColors()
    {
        if (Handler is null)
        {
            return;
        }

        Color scrimBase = WkToneResources.ResolveColor(ColorKeys.Scrim, Colors.Black);
        _drawable.ScrimColor = scrimBase.WithAlpha(0.55f);
        _drawable.HighlightColor = WkToneResources.ResolveColor(ColorKeys.Primary, Colors.White);
        _scrimCanvas.Invalidate();
    }
}
