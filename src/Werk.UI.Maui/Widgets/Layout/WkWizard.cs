using System;
using System.Collections.Generic;
using System.Windows.Input;
using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Multi-step wizard shell composing <see cref="WkStepIndicator"/>, active <see cref="WkWizardStep"/> content with per-step validation, and a responsive <see cref="WkActionBar"/> footer.
/// Use <see cref="WkStepIndicator"/> alone when managing custom step layouts.
/// </summary>
public sealed partial class WkWizard : ContentView
{
    private readonly WkStepIndicator _indicator = new();
    private readonly ContentView _stepHost = new();
    private readonly WkButton _cancelButton = new()
    {
        Text = WkUIStrings.Current.Cancel,
        Variant = WkButtonVariant.Ghost,
        IsVisible = false,
    };
    private readonly WkButton _backButton = new()
    {
        Text = WkUIStrings.Current.Back,
        Variant = WkButtonVariant.Outlined,
    };
    private readonly WkButton _nextButton = new()
    {
        Text = WkUIStrings.Current.Next,
        Variant = WkButtonVariant.Primary,
    };
    private readonly WkCollectionSubscription _stepsSubscription;
    private bool _syncingStep;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkWizard"/> class.
    /// </summary>
    public WkWizard()
    {
        _indicator.StepSelected += OnIndicatorStepSelected;
        _cancelButton.Clicked += (_, _) => RaiseCancelled();
        _backButton.Clicked += (_, _) => MovePrevious();
        _nextButton.Clicked += (_, _) => _ = TryMoveNext();

        WkActionBar footer = new()
        {
            ShowTopDivider = true,
            LeadingAction = _cancelButton,
            SecondaryAction = _backButton,
            PrimaryAction = _nextButton,
        };

        WkDivider stepDivider = new();
        Content = new Grid
        {
            RowSpacing = Spacings.Space200,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto),
            },
            Children = { _indicator, stepDivider, _stepHost, footer },
        };

        Grid.SetRow(_indicator, 0);
        Grid.SetRow(stepDivider, 1);
        Grid.SetRow(_stepHost, 2);
        Grid.SetRow(footer, 3);

        _stepsSubscription = new(this, SyncSteps);
        SyncSteps();
    }

    /// <summary>
    /// Occurs when <see cref="CurrentStepIndex"/> changes.
    /// </summary>
    public event EventHandler<int>? StepChanged;

    /// <summary>
    /// Occurs when the user completes the final step after validation succeeds.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Occurs when the user activates the cancel button while the wizard is enabled.
    /// </summary>
    public event EventHandler? Cancelled;

    /// <summary>
    /// Gets or sets the ordered step descriptors displayed by the wizard.
    /// </summary>
    /// <remarks>Supports dynamic updates when the supplied collection implements <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkWizardStep>? Steps { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the active step.
    /// </summary>
    /// <remarks>Defaults to two-way binding. Values outside the bounds of <see cref="Steps"/> are clamped to <c>[0, Steps.Count - 1]</c>.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int CurrentStepIndex { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can jump to steps directly through the <see cref="WkStepIndicator"/> header.
    /// </summary>
    [BindableProperty]
    public partial bool AllowStepNavigation { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the cancel button is shown in the footer action bar.
    /// </summary>
    [BindableProperty]
    public partial bool ShowCancelButton { get; set; }

    /// <summary>
    /// Gets or sets the label displayed on the back button.
    /// </summary>
    /// <remarks>Falls back to the localized default label when <see langword="null"/>.</remarks>
    [BindableProperty]
    public partial string? BackText { get; set; }

    /// <summary>
    /// Gets or sets the label displayed on the primary forward button before the final step.
    /// </summary>
    /// <remarks>Falls back to the localized default label when <see langword="null"/>.</remarks>
    [BindableProperty]
    public partial string? NextText { get; set; }

    /// <summary>
    /// Gets or sets the label displayed on the primary button on the final step.
    /// </summary>
    /// <remarks>Falls back to the localized default label when <see langword="null"/>.</remarks>
    [BindableProperty]
    public partial string? FinishText { get; set; }

    /// <summary>
    /// Gets or sets the label displayed on the cancel button.
    /// </summary>
    /// <remarks>Falls back to the localized default label when <see langword="null"/>.</remarks>
    [BindableProperty]
    public partial string? CancelText { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed when the wizard completes.
    /// </summary>
    [BindableProperty]
    public partial ICommand? CompletedCommand { get; set; }

    /// <summary>
    /// Gets or sets the optional command executed when the wizard is cancelled.
    /// </summary>
    [BindableProperty]
    public partial ICommand? CancelledCommand { get; set; }

    /// <summary>
    /// Validates the active step and advances to the next step, or raises completion when on the final step.
    /// </summary>
    /// <returns><see langword="true"/> if validation passed and the wizard advanced or completed; <see langword="false"/> if disabled, <see cref="Steps"/> is empty, or <see cref="WkWizardStep.Validate"/> returned <see langword="false"/>.</returns>
    public bool TryMoveNext()
    {
        if (!IsEnabled || Steps is not { Count: > 0 } steps)
        {
            return false;
        }

        int current = Math.Clamp(CurrentStepIndex, 0, steps.Count - 1);
        if (steps[current].Validate?.Invoke() == false)
        {
            return false;
        }

        if (current >= steps.Count - 1)
        {
            Completed?.Invoke(this, EventArgs.Empty);
            CompletedCommand.TryExecute();

            return true;
        }

        SetStepIndex(current + 1);
        return true;
    }

    /// <summary>
    /// Moves to the previous step when enabled and not already on the first step, bypassing validation.
    /// </summary>
    public void MovePrevious()
    {
        if (!IsEnabled || Steps is not { Count: > 0 } steps)
        {
            return;
        }

        int current = Math.Clamp(CurrentStepIndex, 0, steps.Count - 1);
        if (current > 0)
        {
            SetStepIndex(current - 1);
        }
    }

    /// <summary>
    /// Navigates to the specified step index after clamping it to the available step range.
    /// </summary>
    /// <param name="index">The target zero-based step index.</param>
    /// <remarks>Does nothing if disabled, <see cref="Steps"/> is empty, the clamped target equals the current step, or navigating forward while the current step's <see cref="WkWizardStep.Validate"/> returns <see langword="false"/>.</remarks>
    public void GoToStep(int index)
    {
        if (!IsEnabled || Steps is not { Count: > 0 } steps)
        {
            return;
        }

        int target = Math.Clamp(index, 0, steps.Count - 1);
        int current = Math.Clamp(CurrentStepIndex, 0, steps.Count - 1);
        if (target == current)
        {
            return;
        }

        if (target > current && steps[current].Validate?.Invoke() == false)
        {
            return;
        }

        SetStepIndex(target);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Steps):
                _stepsSubscription.Set(Steps);
                SyncSteps();
                break;
            case nameof(CurrentStepIndex):
                if (!_syncingStep)
                {
                    SyncCurrentStep();
                    StepChanged?.Invoke(this, CurrentStepIndex);
                }

                break;
            case nameof(AllowStepNavigation):
                _indicator.AllowStepSelection = AllowStepNavigation && IsEnabled;
                break;
            case nameof(ShowCancelButton):
                _cancelButton.IsVisible = ShowCancelButton;
                break;
            case nameof(BackText):
                _backButton.Text = BackText ?? WkUIStrings.Current.Back;
                break;
            case nameof(NextText):
            case nameof(FinishText):
                UpdateButtons();
                break;
            case nameof(CancelText):
                _cancelButton.Text = CancelText ?? WkUIStrings.Current.Cancel;
                break;
            case nameof(IsEnabled):
                _indicator.IsEnabled = IsEnabled;
                _indicator.AllowStepSelection = AllowStepNavigation && IsEnabled;
                _stepHost.IsEnabled = IsEnabled;
                _cancelButton.IsEnabled = IsEnabled;
                UpdateButtons();
                break;
        }
    }

    private void OnIndicatorStepSelected(object? sender, int index)
    {
        if (AllowStepNavigation)
        {
            GoToStep(index);
        }
    }

    private void SyncSteps()
    {
        if (Steps is not { Count: > 0 } steps)
        {
            _indicator.Items = [];
            _stepHost.Content = null;
            UpdateButtons();
            return;
        }

        WkStepItem[] stepItems = new WkStepItem[steps.Count];
        for (int i = 0; i < steps.Count; i++)
        {
            WkWizardStep step = steps[i];
            stepItems[i] = new WkStepItem
            {
                Title = step.Title,
                Subtitle = step.Subtitle,
                Glyph = step.Glyph,
            };
        }

        _indicator.Items = stepItems;
        _indicator.AllowStepSelection = AllowStepNavigation && IsEnabled;
        SyncCurrentStep();
    }

    private void SyncCurrentStep()
    {
        if (Steps is not { Count: > 0 } steps)
        {
            _stepHost.Content = null;
            UpdateButtons();
            return;
        }

        int clamped = Math.Clamp(CurrentStepIndex, 0, steps.Count - 1);
        if (clamped != CurrentStepIndex)
        {
            using (new WkSyncScope(ref _syncingStep))
            {
                CurrentStepIndex = clamped;
            }
        }

        _indicator.CurrentStep = clamped;
        _stepHost.Content = steps[clamped].Content;
        UpdateButtons();
    }

    private void SetStepIndex(int next)
    {
        using (new WkSyncScope(ref _syncingStep))
        {
            CurrentStepIndex = next;
        }

        SyncCurrentStep();
        StepChanged?.Invoke(this, next);
    }

    private void UpdateButtons()
    {
        int count = Steps?.Count ?? 0;
        int current = count > 0 ? Math.Clamp(CurrentStepIndex, 0, count - 1) : 0;
        bool isFirst = current <= 0;
        bool isLast = count > 0 && current >= count - 1;

        _backButton.IsEnabled = IsEnabled && count > 0 && !isFirst;
        _nextButton.IsEnabled = IsEnabled && count > 0;
        _nextButton.Text = isLast
            ? (FinishText ?? WkUIStrings.Current.Finish)
            : (NextText ?? WkUIStrings.Current.Next);
        _nextButton.Glyph = isLast ? MaterialGlyphs.Check : MaterialGlyphs.ArrowForward;
    }

    private void RaiseCancelled()
    {
        if (!IsEnabled)
        {
            return;
        }

        Cancelled?.Invoke(this, EventArgs.Empty);
        CancelledCommand.TryExecute();
    }
}
