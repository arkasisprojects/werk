using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Inline tinted status banner displaying an icon, message, optional title, action link, and dismiss button for page- or form-level feedback.
/// Use <see cref="Overlays.WkSnackbar"/> for transient toast notifications.
/// </summary>
public sealed partial class WkBanner : Border
{
    private readonly WkIcon _icon;
    private readonly WkLabel _titleLabel;
    private readonly WkLabel _messageLabel;
    private readonly BoxView _actionStateLayer;
    private readonly WkLabel _actionLabel;
    private readonly SfEffectsView _actionEffects;
    private readonly Border _actionBorder;
    private readonly VerticalStackLayout _textStack;
    private readonly WkIconButton _dismissButton;
    private readonly WkCommandSubscription _actionSubscription;
    private readonly WkCommandSubscription _dismissSubscription;
    private readonly WkPointerState _actionPointer;
    private EventHandler? _actionClicked;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkBanner"/> class.
    /// </summary>
    public WkBanner()
    {
        this.Padding(Spacings.Space150);
        StrokeThickness = ControlSizes.StrokeThin;
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Medium) };

        Content = new Grid
        {
            ColumnSpacing = Spacings.Space150,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Auto,
                GridLength.Star,
                GridLength.Auto
            ),
            Children =
            {
                new WkIcon { Size = WkSize.Medium }
                    .CenterVertical()
                    .Assign(out _icon)
                    .Column(0),
                new VerticalStackLayout
                {
                    Spacing = Spacings.Space25,
                    Children =
                    {
                        new WkLabel { Variant = WkLabelVariant.TitleSmall }
                            .IsVisible(false)
                            .Assign(out _titleLabel),
                        new WkLabel { Variant = WkLabelVariant.BodySmall }.Assign(
                            out _messageLabel
                        ),
                        new Border
                        {
                            StrokeThickness = ControlSizes.StrokeNone,
                            Stroke = Brush.Transparent,
                            StrokeShape = new RoundRectangle
                            {
                                CornerRadius = new CornerRadius(CornerRadii.Small),
                            },
                            Content = WkToneResources
                                .CreateEffectsView(
                                    new Grid
                                    {
                                        Children =
                                        {
                                            new BoxView { InputTransparent = true, Opacity = 0.0 }
                                                .Fill()
                                                .Assign(out _actionStateLayer),
                                            new WkLabel { Variant = WkLabelVariant.LabelLarge }
                                                .Padding(Spacings.Space100, Spacings.Space50)
                                                .CenterVertical()
                                                .Assign(out _actionLabel),
                                        },
                                    }
                                )
                                .Assign(out _actionEffects),
                        }
                            .Padding(0)
                            .Margins(top: Spacings.Space50)
                            .Start()
                            .IsVisible(false)
                            .Assign(out _actionBorder),
                    },
                }
                    .CenterVertical()
                    .Assign(out _textStack)
                    .Column(1),
                new WkIconButton { Glyph = MaterialGlyphs.Close, Size = WkSize.Small }
                    .CenterVertical()
                    .IsVisible(false)
                    .Assign(out _dismissButton)
                    .Column(2),
            },
        };

        _actionPointer = new(_actionBorder, UpdateActionInteractionState);
        _actionEffects.TouchUp += OnActionTapped;
        _dismissButton.Clicked += OnDismissClicked;
        _actionSubscription = new(this, UpdateCommandStates);
        _dismissSubscription = new(this, UpdateCommandStates);
        SemanticProperties.SetDescription(_dismissButton, WkUIStrings.Current.Dismiss);
        WkAccessibility.SetDecorative(_icon);
        WkAccessibility.SetDecorative(_actionStateLayer);
        WkAccessibility.SetDecorative(_actionLabel);
        ApplyTone();
        UpdateVerticalAlignment();
        UpdateCommandStates();
    }

    /// <summary>
    /// Occurs when the banner's action link is activated while enabled.
    /// </summary>
    /// <remarks>
    /// Raised immediately before executing <see cref="ActionCommand"/>.
    /// </remarks>
    public event EventHandler? ActionClicked
    {
        add
        {
            _actionClicked += value;
            UpdateCommandStates();
        }
        remove
        {
            _actionClicked -= value;
            UpdateCommandStates();
        }
    }

    /// <summary>
    /// Occurs when the dismiss button is activated while enabled.
    /// </summary>
    /// <remarks>
    /// Raised immediately before executing <see cref="DismissCommand"/>.
    /// </remarks>
    public event EventHandler? Dismissed;

    /// <summary>
    /// Gets or sets the optional heading displayed above <see cref="Message"/>.
    /// </summary>
    [BindableProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Gets or sets the primary body text displayed in the banner.
    /// </summary>
    [BindableProperty]
    public partial string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the semantic tone controlling the banner's colors and leading icon.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="WkTone.Info"/>. Uses check, warning, or error glyphs for <see cref="WkTone.Success"/>, <see cref="WkTone.Warning"/>, and <see cref="WkTone.Error"/> respectively, and an info glyph for all other tones.
    /// </remarks>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Info;

    /// <summary>
    /// Gets or sets the label for the optional inline action link.
    /// </summary>
    /// <remarks>
    /// The action link is hidden when null or whitespace, and is only interactive when <see cref="ActionCommand"/> or <see cref="ActionClicked"/> is attached and executable.
    /// </remarks>
    [BindableProperty]
    public partial string? ActionText { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the action link is activated.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ActionCommand { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="ActionCommand"/> and its <see cref="ICommand.CanExecute"/> check.
    /// </summary>
    [BindableProperty]
    public partial object? ActionCommandParameter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the trailing dismiss button is visible.
    /// </summary>
    [BindableProperty]
    public partial bool IsDismissible { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the dismiss button is activated.
    /// </summary>
    [BindableProperty]
    public partial ICommand? DismissCommand { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Title):
                _titleLabel.Text = Title ?? string.Empty;
                _titleLabel.IsVisible = !string.IsNullOrWhiteSpace(Title);
                UpdateVerticalAlignment();
                break;
            case nameof(Message):
                _messageLabel.Text = Message ?? string.Empty;
                break;
            case nameof(Tone):
                ApplyTone();
                break;
            case nameof(ActionText):
            case nameof(ActionCommandParameter):
                _actionLabel.Text = ActionText ?? string.Empty;
                _actionBorder.IsVisible = !string.IsNullOrWhiteSpace(ActionText);
                UpdateVerticalAlignment();
                UpdateCommandStates();
                break;
            case nameof(ActionCommand):
                _actionSubscription.Set(ActionCommand);
                UpdateCommandStates();
                break;
            case nameof(IsDismissible):
                _dismissButton.IsVisible = IsDismissible;
                break;
            case nameof(DismissCommand):
                _dismissSubscription.Set(DismissCommand);
                UpdateCommandStates();
                break;
            case nameof(IsEnabled):
                _icon.IsEnabled = IsEnabled;
                _titleLabel.IsEnabled = IsEnabled;
                _messageLabel.IsEnabled = IsEnabled;
                UpdateCommandStates();
                break;
        }
    }

    private bool IsActionEnabled()
    {
        return IsEnabled
            && (ActionCommand is not null || _actionClicked is not null)
            && _actionSubscription.CanExecute(ActionCommandParameter);
    }

    private bool IsDismissEnabled()
    {
        return IsEnabled && _dismissSubscription.CanExecute();
    }

    private void UpdateActionInteractionState()
    {
        bool actionEnabled = IsActionEnabled();
        if (!actionEnabled)
        {
            _actionPointer.Reset();
        }

        _actionStateLayer.Opacity = _actionPointer.ResolveOpacity(actionEnabled);
    }

    private void UpdateCommandStates()
    {
        bool actionEnabled = IsActionEnabled();
        bool dismissEnabled = IsDismissEnabled();
        if (!actionEnabled)
        {
            _actionPointer.Reset();
        }

        _actionLabel.IsEnabled = actionEnabled;
        WkToneResources.SetInteractive(_actionEffects, actionEnabled);
        _dismissButton.IsEnabled = dismissEnabled;
        ApplyTone();
        UpdateActionInteractionState();
        WkAccessibility.SetSemantics(_actionEffects, ActionText);
    }

    private void OnActionTapped(object? sender, EventArgs e)
    {
        if (!IsActionEnabled())
        {
            return;
        }

        _actionClicked?.Invoke(this, EventArgs.Empty);
        ActionCommand.TryExecute(ActionCommandParameter);
    }

    private void OnDismissClicked(object? sender, EventArgs e)
    {
        if (!IsDismissEnabled())
        {
            return;
        }

        Dismissed?.Invoke(this, EventArgs.Empty);
        DismissCommand.TryExecute();
    }

    private void ApplyTone()
    {
        (_, string containerKey, string onContainerKey) = WkToneResources.Resolve(Tone);
        WkToneResources.SetDynamicBackground(
            this,
            IsEnabled ? containerKey : ColorKeys.OnSurfaceDisabledContainer
        );
        WkToneResources.SetDynamicStroke(
            this,
            IsEnabled ? ColorKeys.OutlineVariant : ColorKeys.OutlineDisabled
        );

        _icon.Glyph = Tone switch
        {
            WkTone.Success => MaterialGlyphs.CheckCircle,
            WkTone.Warning => MaterialGlyphs.Warning,
            WkTone.Error => MaterialGlyphs.Error,
            _ => MaterialGlyphs.Info,
        };
        _icon.CustomColorKey = IsEnabled ? onContainerKey : ColorKeys.OnSurfaceDisabled;

        string textColorKey = IsEnabled ? onContainerKey : ColorKeys.OnSurfaceDisabled;
        _titleLabel.CustomColorKey = textColorKey;
        _messageLabel.CustomColorKey = textColorKey;

        string actionColorKey = IsActionEnabled() ? onContainerKey : ColorKeys.OnSurfaceDisabled;
        _actionLabel.CustomColorKey = actionColorKey;
        _actionStateLayer.SetDynamicResource(BoxView.ColorProperty, onContainerKey);
        _ = WkToneResources.ApplyEffectsBrushes(_actionEffects, onContainerKey);
        _dismissButton.Tone = Tone == WkTone.Default ? WkTone.Muted : Tone;
        _dismissButton.IconColorKey = IsEnabled ? onContainerKey : null;
    }

    private void UpdateVerticalAlignment()
    {
        bool multiSection =
            !string.IsNullOrWhiteSpace(Title) || !string.IsNullOrWhiteSpace(ActionText);
        LayoutOptions vertical = multiSection ? LayoutOptions.Start : LayoutOptions.Center;
        _icon.VerticalOptions = vertical;
        _icon.Margin = multiSection
            ? new Thickness(0.0, Spacings.Space25, 0.0, 0.0)
            : Thickness.Zero;
        _textStack.VerticalOptions = vertical;
        _dismissButton.VerticalOptions = vertical;
    }
}
