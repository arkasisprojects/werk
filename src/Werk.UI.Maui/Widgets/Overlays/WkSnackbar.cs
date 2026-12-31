using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.EffectsView;
using Syncfusion.Maui.Toolkit.Popup;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Overlays;

/// <summary>
/// Static helper for displaying transient toast notifications with semantic tone and an optional action button via <see cref="ShowAsync"/>.
/// Use <see cref="Feedback.WkBanner"/> for persistent inline page messages.
/// </summary>
public static partial class WkSnackbar
{
    private const double MaxWidth = 460.0;
    private const double DefaultWidth = 360.0;
    private const double HorizontalWindowMargin = 32.0;
    private const double BottomMargin = Spacings.Space600;
    private const int CloseAnimationTimeoutMs = 500;
    private const double ActionColumnOverhead = 96.0;
    private const double MinUsableTextWidth = 120.0;
    private const double AvgCharWidthFactor = 0.55;
    private const double ScaledLineHeightFactor = 1.75;
    private const int MinCharsPerLine = 12;
    private const int MaxMessageLines = 3;
    private const int DefaultDurationSeconds = 4;
    private static readonly TimeSpan MaxDuration = TimeSpan.FromDays(1);

    private static readonly TimeSpan _defaultDuration = TimeSpan.FromSeconds(
        DefaultDurationSeconds
    );
    private static readonly SemaphoreSlim _gate = new(1, 1);
    private static Task _queueTail = Task.CompletedTask;
    private static SfPopup? _activePopup;
    private static TaskCompletionSource? _activeDismissTcs;
    private static Func<bool>? _activeTryMarkDismissed;

    /// <summary>
    /// Displays a transient bottom-anchored snackbar notification and waits until it is dismissed or expires.
    /// </summary>
    /// <param name="message">The notification text to display (maximum 3 lines).</param>
    /// <param name="tone">The semantic tone controlling colors and leading status icon. Defaults to <see cref="WkTone.Default"/>.</param>
    /// <param name="actionText">Optional label for an inline action button; omitted when <see langword="null"/> or whitespace.</param>
    /// <param name="action">Optional callback invoked after dismissing the snackbar when the action button is tapped.</param>
    /// <param name="duration">Optional display duration. Defaults to 4 seconds when <see langword="null"/> or non-positive, and is capped at 1 day.</param>
    /// <param name="enqueue"><see langword="true"/> to wait behind any currently visible or queued snackbar; <see langword="false"/> to dismiss the active snackbar immediately.</param>
    /// <param name="cancellationToken">Token used to cancel waiting in the queue or dismiss the displayed snackbar early.</param>
    /// <returns>A task that completes when the snackbar finishes dismissing, or is canceled when <paramref name="cancellationToken"/> is signaled.</returns>
    public static async Task ShowAsync(
        string message,
        WkTone tone = WkTone.Default,
        string? actionText = null,
        Action? action = null,
        TimeSpan? duration = null,
        bool enqueue = false,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        message ??= string.Empty;

        SfPopup popup;
        TaskCompletionSource finishedTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource dismissTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource closedTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int dismissed = 0;
        bool TryMarkDismissed()
        {
            return Interlocked.Exchange(ref dismissed, 1) == 0;
        }

        try
        {
            if (enqueue)
            {
                Task waitFor;
                await _gate.WaitAsync(cancellationToken);
                try
                {
                    waitFor = _queueTail;
                    _queueTail = finishedTcs.Task;
                }
                finally
                {
                    _ = _gate.Release();
                }

                await waitFor.WaitAsync(cancellationToken);
                while (true)
                {
                    Task? waitActive = null;
                    await _gate.WaitAsync(cancellationToken);
                    try
                    {
                        if (_activePopup is not null && _activeDismissTcs is { } activeDismiss)
                        {
                            waitActive = activeDismiss.Task;
                        }
                        else
                        {
                            popup = await PresentOnMainThreadAsync(
                                message,
                                tone,
                                actionText,
                                action,
                                dismissTcs,
                                closedTcs,
                                TryMarkDismissed,
                                cancellationToken
                            );
                            break;
                        }
                    }
                    finally
                    {
                        _ = _gate.Release();
                    }

                    await waitActive.WaitAsync(cancellationToken);
                }
            }
            else
            {
                await _gate.WaitAsync(cancellationToken);
                try
                {
                    await DismissActiveCoreAsync();
                    if (_queueTail.IsCompleted)
                    {
                        _queueTail = finishedTcs.Task;
                    }

                    popup = await PresentOnMainThreadAsync(
                        message,
                        tone,
                        actionText,
                        action,
                        dismissTcs,
                        closedTcs,
                        TryMarkDismissed,
                        cancellationToken
                    );
                }
                finally
                {
                    _ = _gate.Release();
                }
            }

            TimeSpan effectiveDuration = duration is { Ticks: > 0 } custom
                ? custom > MaxDuration
                    ? MaxDuration
                    : custom
                : _defaultDuration;

            try
            {
                using CancellationTokenSource delayCts =
                    CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                Task delayTask = Task.Delay(effectiveDuration, delayCts.Token);
                Task completed = await Task.WhenAny(delayTask, dismissTcs.Task);
                delayCts.Cancel();
                if (completed == delayTask)
                {
                    await delayTask;
                }
            }
            finally
            {
                await CleanupPopupIfCurrentAsync(popup, dismissTcs, closedTcs, TryMarkDismissed);
            }
        }
        finally
        {
            _ = finishedTcs.TrySetResult();
        }
    }

    /// <summary>
    /// Dismisses the currently displayed snackbar, if one is active.
    /// </summary>
    /// <returns>A task that completes once the dismissal request has been dispatched.</returns>
    public static async Task DismissAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await DismissActiveCoreAsync();
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    private static Task<SfPopup> PresentOnMainThreadAsync(
        string message,
        WkTone tone,
        string? actionText,
        Action? action,
        TaskCompletionSource dismissTcs,
        TaskCompletionSource closedTcs,
        Func<bool> tryMarkDismissed,
        CancellationToken cancellationToken
    )
    {
        return MainThread.InvokeOnMainThreadAsync(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            SfPopup created = CreatePopup(
                message,
                tone,
                actionText,
                action,
                dismissTcs,
                tryMarkDismissed
            );
            created.Closed += (_, _) =>
            {
                _ = tryMarkDismissed();
                WkPopupFactory.DetachPopup(created, clearContentTemplate: true);
                _ = dismissTcs.TrySetResult();
                _ = closedTcs.TrySetResult();
            };
            try
            {
                ShowPopupAtBottom(
                    created,
                    message,
                    !string.IsNullOrWhiteSpace(actionText),
                    tone != WkTone.Default
                );
            }
            catch
            {
                WkPopupFactory.DetachPopup(created, clearContentTemplate: true);
                throw;
            }

            _activePopup = created;
            _activeDismissTcs = dismissTcs;
            _activeTryMarkDismissed = tryMarkDismissed;
            return created;
        });
    }

    private static async Task DismissActiveCoreAsync()
    {
        SfPopup? previous = _activePopup;
        TaskCompletionSource? previousDismiss = _activeDismissTcs;
        Func<bool>? previousTryMarkDismissed = _activeTryMarkDismissed;
        _activePopup = null;
        _activeDismissTcs = null;
        _activeTryMarkDismissed = null;

        if (previousDismiss is not null)
        {
            _ = previousDismiss.TrySetResult();
        }

        if (previous is not null && previousTryMarkDismissed?.Invoke() != false)
        {
            await MainThread.InvokeOnMainThreadAsync(previous.Dismiss);
        }
    }

    private static async Task CleanupPopupIfCurrentAsync(
        SfPopup popup,
        TaskCompletionSource dismissTcs,
        TaskCompletionSource closedTcs,
        Func<bool> tryMarkDismissed
    )
    {
        bool isCurrent;
        await _gate.WaitAsync();
        try
        {
            isCurrent = ReferenceEquals(_activePopup, popup);
            if (isCurrent)
            {
                _activePopup = null;
                if (ReferenceEquals(_activeDismissTcs, dismissTcs))
                {
                    _activeDismissTcs = null;
                    _activeTryMarkDismissed = null;
                }

                if (tryMarkDismissed())
                {
                    await MainThread.InvokeOnMainThreadAsync(popup.Dismiss);
                }
            }
        }
        finally
        {
            _ = _gate.Release();
        }

        if (isCurrent && !closedTcs.Task.IsCompleted)
        {
            try
            {
                await closedTcs.Task.WaitAsync(TimeSpan.FromMilliseconds(CloseAnimationTimeoutMs));
            }
            catch (TimeoutException) { }
        }
    }

    private static SfPopup CreatePopup(
        string message,
        WkTone tone,
        string? actionText,
        Action? action,
        TaskCompletionSource dismissTcs,
        Func<bool> tryMarkDismissed
    )
    {
        (string containerKey, string textKey, string actionKey, string? leadingGlyph) = tone switch
        {
            WkTone.Error => (
                ColorKeys.ErrorContainer,
                ColorKeys.OnErrorContainer,
                ColorKeys.OnErrorContainer,
                MaterialGlyphs.Error
            ),
            WkTone.Success => (
                ColorKeys.SuccessContainer,
                ColorKeys.OnSuccessContainer,
                ColorKeys.OnSuccessContainer,
                MaterialGlyphs.CheckCircle
            ),
            WkTone.Warning => (
                ColorKeys.WarningContainer,
                ColorKeys.OnWarningContainer,
                ColorKeys.OnWarningContainer,
                MaterialGlyphs.Warning
            ),
            WkTone.Info => (
                ColorKeys.InfoContainer,
                ColorKeys.OnInfoContainer,
                ColorKeys.OnInfoContainer,
                MaterialGlyphs.Info
            ),
            _ => (
                ColorKeys.InverseSurface,
                ColorKeys.InverseOnSurface,
                ColorKeys.InversePrimary,
                null
            ),
        };

        PopupStyle style = new()
        {
            CornerRadius = new CornerRadius(CornerRadii.Small),
            HasShadow = true,
            StrokeThickness = tone == WkTone.Default ? 0 : (int)ControlSizes.StrokeThin,
            PopupBackground = WkToneResources.CreateDynamicBrush(containerKey),
            OverlayColor = Brush.Transparent,
        };
        if (tone == WkTone.Default)
        {
            style.Stroke = Colors.Transparent;
        }
        else
        {
            WkPopupFactory.TrackStrokeStyle(style, ColorKeys.OutlineVariant);
        }

        SfPopup popup = new()
        {
            ShowHeader = false,
            ShowFooter = false,
            ShowCloseButton = false,
            ShowOverlayAlways = false,
            StaysOpen = true,
            OverlayMode = PopupOverlayMode.Transparent,
            AutoSizeMode = PopupAutoSizeMode.Height,
            AnimationMode = PopupAnimationMode.SlideOnBottom,
            AnimationDuration = Motion.Short4,
            Padding = Thickness.Zero,
            PopupStyle = style,
        };

        popup.ContentTemplate = new DataTemplate(() =>
            BuildContent(
                popup,
                message,
                containerKey,
                textKey,
                actionKey,
                leadingGlyph,
                actionText,
                action,
                dismissTcs,
                tryMarkDismissed
            )
        );
        return popup;
    }

    private static Grid BuildContent(
        SfPopup popup,
        string message,
        string containerKey,
        string textKey,
        string actionKey,
        string? leadingGlyph,
        string? actionText,
        Action? action,
        TaskCompletionSource dismissTcs,
        Func<bool> tryMarkDismissed
    )
    {
        List<ColumnDefinition> columns = [];
        Grid contentGrid = new Grid { ColumnSpacing = Spacings.Space125 }
            .MinHeight(ControlSizes.HeaderMinHeight)
            .Padding(Spacings.Space200, Spacings.Space125)
            .DynamicResource(VisualElement.BackgroundColorProperty, containerKey);

        int columnIndex = 0;

        if (!string.IsNullOrEmpty(leadingGlyph))
        {
            columns.Add(new ColumnDefinition(GridLength.Auto));
            WkIcon leadingIcon = new WkIcon
            {
                Glyph = leadingGlyph,
                Size = WkSize.Small,
                CustomColorKey = actionKey,
            }.Center();
            WkAccessibility.SetDecorative(leadingIcon);
            contentGrid.Children.Add(leadingIcon.Column(columnIndex++));
        }

        columns.Add(new ColumnDefinition(GridLength.Star));
        contentGrid.Children.Add(
            new WkLabel
            {
                Text = message,
                Variant = WkLabelVariant.BodyMedium,
                CustomColorKey = textKey,
                LineBreakMode = LineBreakMode.WordWrap,
                MaxLines = MaxMessageLines,
            }
                .CenterVertical()
                .Column(columnIndex++)
        );

        if (!string.IsNullOrWhiteSpace(actionText))
        {
            columns.Add(new ColumnDefinition(GridLength.Auto));
            contentGrid.Children.Add(
                CreateActionButton(
                        popup,
                        actionText,
                        actionKey,
                        action,
                        dismissTcs,
                        tryMarkDismissed
                    )
                    .Column(columnIndex++)
            );
        }

        columns.Add(new ColumnDefinition(GridLength.Auto));
        WkIconButton closeButton = new()
        {
            Glyph = MaterialGlyphs.Close,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            IconColorKey = textKey,
        };
        WkAccessibility.SetSemantics(closeButton, WkUIStrings.Current.Close);
        closeButton.Clicked += (_, _) =>
        {
            if (!tryMarkDismissed())
            {
                return;
            }

            _ = dismissTcs.TrySetResult();
            popup.Dismiss();
        };
        contentGrid.Children.Add(closeButton.CenterVertical().Column(columnIndex));

        contentGrid.ColumnDefinitions = [.. columns];
        return contentGrid;
    }

    private static Border CreateActionButton(
        SfPopup popup,
        string actionText,
        string actionKey,
        Action? action,
        TaskCompletionSource dismissTcs,
        Func<bool> tryMarkDismissed
    )
    {
        BoxView stateLayer = new BoxView { InputTransparent = true, Opacity = 0.0 }
            .Fill()
            .DynamicResource(BoxView.ColorProperty, actionKey);
        WkLabel label = new WkLabel
        {
            Text = actionText,
            Variant = WkLabelVariant.LabelLarge,
            CustomColorKey = actionKey,
        }
            .Padding(Spacings.Space100, Spacings.Space50)
            .Center();
        WkAccessibility.SetDecorative(stateLayer);
        WkAccessibility.SetDecorative(label);

        SfEffectsView effectsView = WkToneResources.CreateEffectsView(
            new Grid { Children = { stateLayer, label } },
            actionKey
        );
        Border border = new Border
        {
            StrokeThickness = ControlSizes.StrokeNone,
            Stroke = Brush.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Content = effectsView,
        }
            .Padding(0)
            .CenterVertical();

        _ = new WkPointerState(border, state =>
            stateLayer.Opacity = state.ResolveOpacity(enabled: true)
        );
        effectsView.TouchUp += (_, _) =>
        {
            if (!tryMarkDismissed())
            {
                return;
            }

            _ = dismissTcs.TrySetResult();
            popup.Dismiss();
            action?.Invoke();
        };
        WkAccessibility.SetSemantics(effectsView, actionText);
        return border;
    }

    private static void ShowPopupAtBottom(
        SfPopup popup,
        string message,
        bool hasAction,
        bool hasLeadingGlyph
    )
    {
        Size viewport = WkPopupFactory.GetViewportSize();
        double availableWidth = Math.Max(1.0, viewport.Width - HorizontalWindowMargin);
        double width = viewport.Width > 0.0 ? Math.Min(MaxWidth, availableWidth) : DefaultWidth;

        popup.WidthRequest = width;

        if (viewport.Width > 0.0 && viewport.Height > 0.0)
        {
            double x = Math.Max(0.0, (viewport.Width - width) / 2.0);
            double bottomOffset = EstimateBottomOffset(message, hasAction, hasLeadingGlyph, width);
            double y = Math.Max(Spacings.Space300, viewport.Height - bottomOffset);
            popup.Show(x, y);
        }
        else
        {
            popup.Show();
        }

        WkAccessibility.Announce(message);
    }

    private static double EstimateBottomOffset(
        string message,
        bool hasAction,
        bool hasLeadingGlyph,
        double popupWidth
    )
    {
        double horizontalOverhead =
            (Spacings.Space200 * 2.0) + ControlSizes.SmallControlHeight + Spacings.Space125;
        if (hasLeadingGlyph)
        {
            horizontalOverhead += ControlSizes.IconSmall + Spacings.Space125;
        }

        if (hasAction)
        {
            horizontalOverhead += ActionColumnOverhead + Spacings.Space125;
        }

        double usableTextWidth = Math.Max(MinUsableTextWidth, popupWidth - horizontalOverhead);
        double fontSize = Theme.Typography.BodyMedium.FontSize;
        int charsPerLine = Math.Max(
            MinCharsPerLine,
            (int)Math.Floor(usableTextWidth / (fontSize * AvgCharWidthFactor))
        );
        int lineCount = 0;
        foreach (string paragraph in message.Split('\n'))
        {
            lineCount += Math.Max(
                1,
                (int)Math.Ceiling(Math.Max(1, paragraph.Length) / (double)charsPerLine)
            );
        }

        int clampedLines = Math.Clamp(lineCount, 1, MaxMessageLines);
        double estimatedHeight = Math.Max(
            ControlSizes.HeaderMinHeight,
            (Spacings.Space125 * 2.0) + (clampedLines * (fontSize * ScaledLineHeightFactor))
        );
        return estimatedHeight + BottomMargin;
    }
}
