using System;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Transparent clickable wrapper that adds rounded-corner clipped ripple, command execution, and semantics to any custom view without card chrome.
/// Use <see cref="WkCard"/> when you also want a card surface.
/// </summary>
public sealed partial class WkPressable : ContentView
{
    private readonly RoundRectangle _ownedStrokeShape;
    private readonly SfEffectsView _effectsView;
    private readonly ContentView _bodyHost;
    private readonly WkCommandSubscription _commandSubscription;
    private readonly WkPointerState _pointer;
    private EventHandler? _clicked;

    /// <summary>
    /// Initializes a new instance of <see cref="WkPressable"/>.
    /// </summary>
    public WkPressable()
    {
        CornerRadius radius = new(CornerRadii.Small);
        _ownedStrokeShape = new RoundRectangle { CornerRadius = radius };
        CornerRadius = radius;

        Content = new Border
        {
            StrokeShape = _ownedStrokeShape,
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            BackgroundColor = Colors.Transparent,
            Content = WkToneResources
                .CreateEffectsView(new ContentView().Assign(out _bodyHost), isInteractive: false)
                .Assign(out _effectsView),
        }.Padding(0);

        _commandSubscription = new(this, UpdateInteractivity);
        _pointer = WkPointerState.AttachHoverBackground(_effectsView, () =>
            IsEnabled && IsInteractive && _commandSubscription.CanExecute(CommandParameter)
        );
        _effectsView.TouchUp += OnTouchUp;
        UpdateInteractivity();
    }

    /// <summary>
    /// Occurs when an enabled, interactive pressable surface is tapped.
    /// </summary>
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
    /// Gets or sets the content view hosted inside the pressable surface.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets the padding applied around <see cref="BodyContent"/>.
    /// </summary>
    [BindableProperty]
    public partial Thickness ContentPadding { get; set; }

    /// <summary>
    /// Gets or sets the corner radius used to clip the ripple and hover state layer.
    /// </summary>
    /// <remarks>Initialized to <see cref="CornerRadii.Small"/>.</remarks>
    [BindableProperty]
    public partial CornerRadius CornerRadius { get; set; }

    /// <summary>
    /// Gets or sets the command executed when the control is tapped.
    /// </summary>
    /// <remarks>The control's interactivity tracks <see cref="ICommand.CanExecute(object?)"/>.</remarks>
    [BindableProperty]
    public partial ICommand? Command { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="Command"/>.
    /// </summary>
    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether tap handling, hover feedback, ripple effects, and forwarded semantics are active. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool IsInteractive { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(BodyContent):
                _bodyHost.Content = BodyContent;
                break;
            case nameof(ContentPadding):
                _bodyHost.Padding = ContentPadding;
                break;
            case nameof(CornerRadius):
                _ownedStrokeShape.CornerRadius = CornerRadius;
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
                    UpdateInteractivity();
                }

                break;
        }
    }

    private void OnTouchUp(object? sender, EventArgs e)
    {
        if (!IsEnabled || !IsInteractive || !_commandSubscription.CanExecute(CommandParameter))
        {
            return;
        }

        if (Command is not null)
        {
            if (!Command.CanExecute(CommandParameter))
            {
                UpdateInteractivity();
                return;
            }

            Command.Execute(CommandParameter);
        }

        _clicked?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateInteractivity()
    {
        bool canTap =
            IsEnabled && IsInteractive && _commandSubscription.CanExecute(CommandParameter);
        if (!canTap)
        {
            _pointer.Reset();
            WkToneResources.SetDynamicBackground(_effectsView, null);
        }

        WkToneResources.SetInteractive(_effectsView, canTap);

        if (IsInteractive)
        {
            WkAccessibility.ForwardSemantics(this, _effectsView);
        }
        else
        {
            WkAccessibility.SetSemantics(_effectsView, null, null);
        }
    }
}
