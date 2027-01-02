using System;
using System.Collections.Generic;
using System.Globalization;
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

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Compact page-navigation bar displaying previous/next arrows, optional first/last buttons, numbered page slots with ellipsis collapsing, and an optional summary label.
/// Pairs directly with <see cref="WkDataTable"/> and paginated lists.
/// </summary>
public sealed partial class WkPagination : ContentView
{
    private const int DefaultSiblingCount = 1;
    private const int MaxSiblingCount = 3;
    private const int EllipsisToken = -1;
    private const double EllipsisWidth = 24.0;
    private const double PageButtonMinWidth = ControlSizes.SmallControlHeight;

    private readonly HorizontalStackLayout _pagesHost;
    private readonly WkIconButton _firstButton;
    private readonly WkIconButton _prevButton;
    private readonly WkIconButton _nextButton;
    private readonly WkIconButton _lastButton;
    private readonly WkLabel _summaryLabel;
    private int _requestedPage = 1;
    private int _lastNotifiedPage = 1;
    private bool _syncingPage;

    /// <summary>
    /// Initializes a new instance of <see cref="WkPagination"/>.
    /// </summary>
    public WkPagination()
    {
        WkUIStrings strings = WkUIStrings.Current;
        _firstButton = CreateNavButton(MaterialGlyphs.FirstPage, strings.FirstPage, () =>
            SelectPage(1)
        );
        _prevButton = CreateNavButton(MaterialGlyphs.ChevronLeft, strings.PreviousPage, () =>
            SelectPage(GetEffectiveCurrentPage() - 1)
        );
        _nextButton = CreateNavButton(MaterialGlyphs.ChevronRight, strings.NextPage, () =>
            SelectPage(GetEffectiveCurrentPage() + 1)
        );
        _lastButton = CreateNavButton(MaterialGlyphs.LastPage, strings.LastPage, () =>
            SelectPage(GetEffectiveTotalPages())
        );

        _pagesHost = new HorizontalStackLayout
        {
            Spacing = Spacings.Space50,
            VerticalOptions = LayoutOptions.Center,
        };
        _summaryLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelMedium,
            Tone = WkTone.Muted,
            IsVisible = false,
        }
            .Margins(left: Spacings.Space150)
            .CenterVertical();

        Content = new HorizontalStackLayout
        {
            Spacing = Spacings.Space50,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                _firstButton,
                _prevButton,
                _pagesHost,
                _nextButton,
                _lastButton,
                _summaryLabel,
            },
        };

        Loaded += OnPaginationLoaded;
        Rebuild();
    }

    /// <summary>
    /// Occurs when the effective 1-based <see cref="CurrentPage"/> changes while the control is loaded.
    /// </summary>
    public event EventHandler<int>? PageChanged;

    /// <summary>
    /// Gets or sets the 1-based active page number. Defaults to <c>1</c>.
    /// </summary>
    /// <remarks>Clamped to the range <c>1</c> through <see cref="TotalPages"/> once the control is loaded. Uses <see cref="BindingMode.TwoWay"/> by default.</remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int CurrentPage { get; set; } = 1;

    /// <summary>
    /// Gets or sets the total number of available pages. Defaults to <c>1</c>.
    /// </summary>
    /// <remarks>Values less than <c>1</c> are treated as <c>1</c>.</remarks>
    [BindableProperty]
    public partial int TotalPages { get; set; } = 1;

    /// <summary>
    /// Gets or sets the number of adjacent page buttons displayed on each side of <see cref="CurrentPage"/> before collapsing with ellipses. Defaults to <c>1</c>.
    /// </summary>
    /// <remarks>Clamped to the range <c>0</c> through <c>3</c>.</remarks>
    [BindableProperty]
    public partial int SiblingCount { get; set; } = DefaultSiblingCount;

    /// <summary>
    /// Gets or sets a value indicating whether first-page and last-page navigation buttons are displayed.
    /// </summary>
    [BindableProperty]
    public partial bool ShowEdgeButtons { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the trailing page summary label is visible.
    /// </summary>
    [BindableProperty]
    public partial bool ShowSummary { get; set; }

    /// <summary>
    /// Gets or sets an optional composite format string for the summary label, receiving the current page and total page count.
    /// </summary>
    /// <remarks>Falls back to <see cref="WkUIStrings.PageSummaryFormat"/> when <see langword="null"/> or empty.</remarks>
    [BindableProperty]
    public partial string? SummaryFormat { get; set; }

    /// <summary>
    /// Gets or sets an optional command executed with the new 1-based page number when <see cref="PageChanged"/> fires.
    /// </summary>
    [BindableProperty]
    public partial ICommand? PageChangedCommand { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(CurrentPage):
                if (_syncingPage)
                {
                    break;
                }

                _requestedPage = CurrentPage;
                if (!IsLoaded)
                {
                    Rebuild();
                    break;
                }

                ReconcileCurrentPage(fireEvent: true);
                Rebuild();
                break;
            case nameof(TotalPages):
                if (IsLoaded)
                {
                    ReconcileCurrentPage(fireEvent: true);
                }

                Rebuild();
                break;
            case nameof(SiblingCount):
            case nameof(ShowEdgeButtons):
            case nameof(ShowSummary):
            case nameof(SummaryFormat):
            case nameof(IsEnabled):
                Rebuild();
                break;
        }
    }

    private static WkIconButton CreateNavButton(string glyph, string description, Action onClicked)
    {
        WkIconButton button = new()
        {
            Glyph = glyph,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        SemanticProperties.SetDescription(button, description);
        button.Clicked += (_, _) => onClicked();
        return button;
    }

    private static List<int> BuildPageTokens(int currentPage, int totalPages, int siblingCount)
    {
        List<int> tokens = [1];
        if (totalPages <= 1)
        {
            return tokens;
        }

        int windowStart = Math.Max(2, currentPage - siblingCount);
        int windowEnd = Math.Min(totalPages - 1, currentPage + siblingCount);

        if (windowStart > 2)
        {
            tokens.Add(windowStart == 3 ? 2 : EllipsisToken);
        }

        for (int page = windowStart; page <= windowEnd; page++)
        {
            tokens.Add(page);
        }

        if (windowEnd < totalPages - 1)
        {
            tokens.Add(windowEnd == totalPages - 2 ? totalPages - 1 : EllipsisToken);
        }

        tokens.Add(totalPages);
        return tokens;
    }

    private int GetEffectiveTotalPages()
    {
        return Math.Max(1, TotalPages);
    }

    private int GetEffectiveCurrentPage()
    {
        int raw = IsLoaded ? CurrentPage : _requestedPage;
        return Math.Clamp(raw, 1, GetEffectiveTotalPages());
    }

    private void OnPaginationLoaded(object? sender, EventArgs e)
    {
        ReconcileCurrentPage(fireEvent: false);
        _lastNotifiedPage = CurrentPage;
        Rebuild();
    }

    private void ReconcileCurrentPage(bool fireEvent)
    {
        int clamped = Math.Clamp(_requestedPage, 1, GetEffectiveTotalPages());
        bool changed = clamped != CurrentPage;
        _requestedPage = clamped;

        if (changed)
        {
            using (new WkSyncScope(ref _syncingPage))
            {
                CurrentPage = clamped;
            }
        }

        if (fireEvent && IsLoaded && clamped != _lastNotifiedPage)
        {
            _lastNotifiedPage = clamped;
            PageChanged?.Invoke(this, clamped);
            PageChangedCommand.TryExecute(clamped);
        }
    }

    private void SelectPage(int target)
    {
        if (!IsEnabled)
        {
            return;
        }

        int clamped = Math.Clamp(target, 1, GetEffectiveTotalPages());
        if (clamped == GetEffectiveCurrentPage())
        {
            return;
        }

        CurrentPage = clamped;
    }

    private void Rebuild()
    {
        int total = GetEffectiveTotalPages();
        int current = GetEffectiveCurrentPage();
        int siblings = Math.Clamp(SiblingCount, 0, MaxSiblingCount);

        _firstButton.IsVisible = ShowEdgeButtons;
        _lastButton.IsVisible = ShowEdgeButtons;
        _firstButton.IsEnabled = IsEnabled && current > 1;
        _prevButton.IsEnabled = IsEnabled && current > 1;
        _nextButton.IsEnabled = IsEnabled && current < total;
        _lastButton.IsEnabled = IsEnabled && current < total;

        _summaryLabel.Text = WkUIStrings.Format(
            SummaryFormat,
            WkUIStrings.Current.PageSummaryFormat,
            current,
            total
        );
        _summaryLabel.IsVisible = ShowSummary;
        _summaryLabel.IsEnabled = IsEnabled;

        _pagesHost.Children.Clear();
        List<int> tokens = BuildPageTokens(current, total, siblings);
        for (int i = 0; i < tokens.Count; i++)
        {
            int token = tokens[i];
            if (token == EllipsisToken)
            {
                _pagesHost.Children.Add(
                    new WkLabel
                    {
                        Text = "\u2026",
                        Variant = WkLabelVariant.BodySmall,
                        Tone = WkTone.Muted,
                        WidthRequest = EllipsisWidth,
                        HorizontalTextAlignment = TextAlignment.Center,
                        IsEnabled = IsEnabled,
                    }.CenterVertical()
                );
                continue;
            }

            _pagesHost.Children.Add(BuildPageButton(token, isActive: token == current));
        }
    }

    private Border BuildPageButton(int page, bool isActive)
    {
        RoundRectangle shape = new() { CornerRadius = new CornerRadius(CornerRadii.Small) };
        if (isActive)
        {
            WkLabel activeLabel = new()
            {
                Text = page.ToString(CultureInfo.CurrentCulture),
                Variant = WkLabelVariant.LabelLarge,
                CustomColorKey = IsEnabled ? ColorKeys.OnPrimary : ColorKeys.OnSurfaceDisabled,
                HorizontalTextAlignment = TextAlignment.Center,
                InputTransparent = true,
            };
            Border activeBorder = new()
            {
                MinimumWidthRequest = PageButtonMinWidth,
                HeightRequest = PageButtonMinWidth,
                Padding = new Thickness(Spacings.Space100, 0.0),
                StrokeThickness = ControlSizes.StrokeNone,
                Stroke = Brush.Transparent,
                StrokeShape = shape,
                Content = activeLabel.Center(),
            };
            WkToneResources.SetDynamicBackground(
                activeBorder,
                IsEnabled ? ColorKeys.Primary : ColorKeys.OnSurfaceDisabledContainer
            );
            WkAccessibility.SetSemantics(
                activeBorder,
                WkUIStrings.Format(WkUIStrings.Current.PageCurrentFormat, page)
            );
            return activeBorder;
        }

        WkLabel label = new()
        {
            Text = page.ToString(CultureInfo.CurrentCulture),
            Variant = WkLabelVariant.BodySmall,
            HorizontalTextAlignment = TextAlignment.Center,
            IsEnabled = IsEnabled,
            InputTransparent = true,
        };
        Border border = WkToneResources.CreateHoverSurface(
            new ContentView
            {
                Padding = new Thickness(Spacings.Space100, 0.0),
                Content = label.Center(),
            },
            () => SelectPage(page),
            isInteractive: IsEnabled,
            semanticsDescription: WkUIStrings.Format(WkUIStrings.Current.PageItemFormat, page)
        );
        border.MinimumWidthRequest = PageButtonMinWidth;
        border.HeightRequest = PageButtonMinWidth;
        return border;
    }
}
