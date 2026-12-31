using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Styles;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Rounded surface container in outlined, filled, or elevated variants for grouping content, with optional full-bleed ripple interaction via <see cref="IsInteractive"/>, <see cref="Command"/>, or <see cref="Clicked"/>.
/// Used by <see cref="WkSection"/> and <see cref="WkExpander"/>; use <see cref="WkPressable"/> for clickable non-card regions.
/// </summary>
[ContentProperty(nameof(Content))]
public sealed partial class WkCard : Border, ICrossPlatformLayout
{
    /// <summary>
    /// Identifies the <see cref="Content"/> bindable property.
    /// </summary>
    public static new readonly BindableProperty ContentProperty = BindableProperty.Create(
        nameof(Content),
        typeof(View),
        typeof(WkCard),
        defaultValue: null,
        propertyChanged: OnContentPropertyChanged
    );

    private readonly RoundRectangle _ownedStrokeShape;
    private readonly ContentView _bodyHost;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;
    private SfEffectsView? _effectsView;
    private EventHandler? _clicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkCard"/> class.
    /// </summary>
    public WkCard()
    {
        CornerRadius radius = new(CornerRadii.Medium);
        _ownedStrokeShape = new RoundRectangle { CornerRadius = radius };
        _bodyHost = new ContentView();

        StrokeShape = _ownedStrokeShape;
        CornerRadius = radius;
        this.Padding(Spacings.Space200);
        _bodyHost.Padding = Padding;
        base.Content = _bodyHost;

        _pointer = new(this, OnPointerChanged);
        _commandSubscription = new(this, UpdateInteractivity);
        ApplyVariant();
    }

    /// <summary>
    /// Occurs when an enabled card is tapped.
    /// </summary>
    /// <remarks>
    /// Subscribing to this event activates interactive hover and ripple effects on the card surface.
    /// </remarks>
    public event EventHandler? Clicked
    {
        add
        {
            _clicked += value;
            UpdateInteractivity();
        }
        remove
        {
            _clicked -= value;
            UpdateInteractivity();
        }
    }

    /// <summary>
    /// Gets or sets the visual style variant of the card surface.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkCardVariant.Outlined"/>.
    /// </remarks>
    [BindableProperty]
    public partial WkCardVariant Variant { get; set; } = WkCardVariant.Outlined;

    /// <summary>
    /// Gets or sets the corner radius applied to the card border.
    /// </summary>
    /// <remarks>
    /// Initialized to <see cref="CornerRadii.Medium"/>. Updates the border shape only while the default owned rounded-rectangle shape is in use.
    /// </remarks>
    [BindableProperty]
    public partial CornerRadius CornerRadius { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the card is tapped.
    /// </summary>
    /// <remarks>
    /// Assigning a non-null command enables interactive ripple and hover states and gates card enabledness on <see cref="ICommand.CanExecute(object?)"/>.
    /// </remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="Command"/> when checking executability or invoking execution.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the card displays interactive hover and ripple feedback even without <see cref="Command"/> or <see cref="Clicked"/> handlers.
    /// </summary>
    [BindableProperty]
    public partial bool IsInteractive { get; set; }

    /// <summary>
    /// Gets or sets the content view displayed inside the card's padded body host.
    /// </summary>
    /// <remarks>
    /// Hides <see cref="Border.Content"/> so the card can wrap child content with optional touch-effect hosting without losing padding.
    /// </remarks>
    public new View? Content
    {
        get => (View?)GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Variant):
                ApplyVariant();
                break;
            case nameof(CornerRadius):
                if (ReferenceEquals(StrokeShape, _ownedStrokeShape))
                {
                    _ownedStrokeShape.CornerRadius = CornerRadius;
                }

                break;
            case nameof(Padding):
                _bodyHost.Padding = Padding;
                break;
            case nameof(Command):
                _commandSubscription.Set(Command);
                UpdateInteractivity();
                break;
            case nameof(CommandParameter):
            case nameof(IsInteractive):
            case nameof(IsEnabled):
                UpdateInteractivity();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private static void OnContentPropertyChanged(
        BindableObject bindable,
        object oldValue,
        object newValue
    )
    {
        if (bindable is WkCard card)
        {
            card._bodyHost.Content = newValue as View;
        }
    }

    private bool HasInteractiveBehavior()
    {
        return IsInteractive || Command is not null || _clicked is not null;
    }

    private bool IsEffectivelyEnabled()
    {
        return IsEnabled && _commandSubscription.CanExecute(CommandParameter);
    }

    private void OnCardTouchUp(object? sender, EventArgs e)
    {
        if (!HasInteractiveBehavior() || !IsEffectivelyEnabled())
        {
            UpdateInteractivity();
            return;
        }

        Command?.Execute(CommandParameter);
        _clicked?.Invoke(this, EventArgs.Empty);
    }

    private void OnPointerChanged()
    {
        if (HasInteractiveBehavior())
        {
            ApplyVariant();
        }
    }

    private void ApplyVariant()
    {
        bool effectiveEnabled = IsEffectivelyEnabled();
        bool hovered = HasInteractiveBehavior() && effectiveEnabled && _pointer.IsHovered;

        if (Variant == WkCardVariant.Filled)
        {
            WkToneResources.SetDynamicBackground(
                this,
                effectiveEnabled
                    ? hovered
                        ? ColorKeys.SurfaceContainerHigh
                        : ColorKeys.SurfaceContainerHighest
                    : ColorKeys.OnSurfaceDisabledSubtle
            );
            WkToneResources.SetDynamicStroke(
                this,
                effectiveEnabled ? null : ColorKeys.OutlineDisabled
            );
            WkElevation.SetLevel(this, 0);
            return;
        }

        if (Variant == WkCardVariant.Elevated)
        {
            WkToneResources.SetDynamicBackground(
                this,
                effectiveEnabled
                    ? hovered
                        ? ColorKeys.SurfaceContainer
                        : ColorKeys.SurfaceContainerLow
                    : ColorKeys.OnSurfaceDisabledSubtle
            );
            WkToneResources.SetDynamicStroke(
                this,
                effectiveEnabled ? null : ColorKeys.OutlineDisabled
            );
            WkElevation.SetLevel(this, effectiveEnabled ? 1 : 0);
            return;
        }

        WkToneResources.SetDynamicBackground(
            this,
            effectiveEnabled
                ? hovered
                    ? ColorKeys.SurfaceContainerLow
                    : ColorKeys.Surface
                : ColorKeys.OnSurfaceDisabledSubtle
        );
        WkToneResources.SetDynamicStroke(
            this,
            effectiveEnabled
                ? hovered
                    ? ColorKeys.Outline
                    : ColorKeys.OutlineVariant
                : ColorKeys.OutlineDisabled
        );
        WkElevation.SetLevel(this, 0);
    }

    private void EnsureHostMounted(bool useEffects)
    {
        if (useEffects)
        {
            if (_effectsView is not null && ReferenceEquals(base.Content, _effectsView))
            {
                return;
            }

            base.Content = null;
            if (_effectsView is null)
            {
                _effectsView = WkToneResources.CreateEffectsView(_bodyHost, isInteractive: true);
                _effectsView.TouchUp += OnCardTouchUp;
            }
            else
            {
                _effectsView.Content = _bodyHost;
            }

            base.Content = _effectsView;
            return;
        }

        if (ReferenceEquals(base.Content, _bodyHost))
        {
            return;
        }

        _effectsView?.ClearValue(ContentView.ContentProperty);

        base.Content = _bodyHost;
    }

    private void UpdateInteractivity()
    {
        bool hasInteractiveBehavior = HasInteractiveBehavior();
        bool effectiveEnabled = IsEffectivelyEnabled();
        bool canTap = hasInteractiveBehavior && effectiveEnabled;
        if (!canTap)
        {
            _pointer.Reset();
        }

        EnsureHostMounted(hasInteractiveBehavior);
        if (_effectsView is not null)
        {
            WkToneResources.SetInteractive(_effectsView, canTap);
        }

        ApplyVariant();
        UpdateAccessibility();
    }

    private void UpdateAccessibility()
    {
        if (_effectsView is null)
        {
            return;
        }

        if (HasInteractiveBehavior())
        {
            WkAccessibility.ForwardSemantics(this, _effectsView);
        }
        else
        {
            WkAccessibility.SetSemantics(_effectsView, null, null);
        }
    }

    Size ICrossPlatformLayout.CrossPlatformMeasure(double widthConstraint, double heightConstraint)
    {
        if (base.Content is not IView host)
        {
            return Size.Zero;
        }

        double strokeInset = (Stroke is not null ? Math.Max(0.0, StrokeThickness) : 0.0) * 2.0;
        double availableWidth = double.IsPositiveInfinity(widthConstraint)
            ? double.PositiveInfinity
            : Math.Max(0.0, widthConstraint - strokeInset);
        double availableHeight = double.IsPositiveInfinity(heightConstraint)
            ? double.PositiveInfinity
            : Math.Max(0.0, heightConstraint - strokeInset);

        Size childSize = host.Measure(availableWidth, availableHeight);
        return new Size(childSize.Width + strokeInset, childSize.Height + strokeInset);
    }

    Size ICrossPlatformLayout.CrossPlatformArrange(Rect bounds)
    {
        if (base.Content is not IView host)
        {
            return bounds.Size;
        }

        double stroke = Stroke is not null ? Math.Max(0.0, StrokeThickness) : 0.0;
        double innerWidth = Math.Max(0.0, bounds.Width - (stroke * 2.0));
        double innerHeight = Math.Max(0.0, bounds.Height - (stroke * 2.0));
        _ = host.Arrange(new Rect(bounds.X + stroke, bounds.Y + stroke, innerWidth, innerHeight));
        return bounds.Size;
    }
}
