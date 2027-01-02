using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Samples.Pages;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples;

public sealed partial class SamplesShellPage : ContentPage
{
    private readonly Action<AppTheme> _setTheme;
    private readonly Func<AppTheme> _getTheme;
    private readonly List<ISamplePage> _pages;
    private readonly ContentView _hostSlot = new();
    private readonly WkButton _themeButton;
    private readonly ToolbarItem _themeToolbarItem;
    private readonly WkSearchField _searchField;
    private readonly List<(
        WkLabel Header,
        List<(ISamplePage Page, WkButton Button)> Items
    )> _navGroups = [];
    private readonly WkLabel _emptySearchLabel;

    public SamplesShellPage(Action<AppTheme> setTheme, Func<AppTheme> getTheme)
    {
        _setTheme = setTheme;
        _getTheme = getTheme;
        _pages =
        [
            new WkLabelPage(),
            new WkIconPage(),
            new WkAvatarPage(),
            new WkAvatarGroupPage(),
            new WkKeyCapPage(),
            new WkProgressPage(),
            new WkBadgePage(),
            new WkBadgeOverlayPage(),
            new WkBannerPage(),
            new WkChipPage(),
            new WkChipGroupPage(),
            new WkEmptyStatePage(),
            new WkGaugePage(),
            new WkShimmerPage(),
            new WkStatusIndicatorPage(),
            new WkTypingIndicatorPage(),
            new WkPasswordStrengthMeterPage(),
            new WkBusyOverlayPage(),
            new WkKpiCardPage(),
            new WkValidationSummaryPage(),
            new WkStateViewPage(),
            new WkStepIndicatorPage(),
            new WkTimelinePage(),
            new WkButtonPage(),
            new WkIconButtonPage(),
            new WkSplitButtonPage(),
            new WkFabPage(),
            new WkFabMenuPage(),
            new WkBackToTopButtonPage(),
            new WkTextFieldPage(),
            new WkTextAreaPage(),
            new WkSearchFieldPage(),
            new WkNumericFieldPage(),
            new WkQuantityStepperPage(),
            new WkNumericKeypadPage(),
            new WkTagInputPage(),
            new WkMultiComboBoxPage(),
            new WkMessageComposerPage(),
            new WkInlineEditPage(),
            new WkOtpInputPage(),
            new WkRatingPage(),
            new WkSliderPage(),
            new WkRangeSliderPage(),
            new WkCheckBoxPage(),
            new WkCheckBoxGroupPage(),
            new WkTogglePage(),
            new WkToggleButtonGroupPage(),
            new WkRadioButtonPage(),
            new WkRadioGroupPage(),
            new WkSelectFieldPage(),
            new WkComboBoxPage(),
            new WkDateFieldPage(),
            new WkDateRangeFieldPage(),
            new WkDateTimeFieldPage(),
            new WkTimeFieldPage(),
            new WkDurationPickerPage(),
            new WkMaskedTextFieldPage(),
            new WkColorPickerPage(),
            new WkFilePickerPage(),
            new WkCardPage(),
            new WkPressablePage(),
            new WkListRowPage(),
            new WkSwipeableRowPage(),
            new WkReorderableListPage(),
            new WkTransferListPage(),
            new WkKanbanBoardPage(),
            new WkComparisonSliderPage(),
            new WkImageGalleryPage(),
            new WkCommentThreadPage(),
            new WkChatMessageListPage(),
            new WkAttachmentListPage(),
            new WkDayWeekSchedulePage(),
            new WkExpanderPage(),
            new WkAccordionPage(),
            new WkWizardPage(),
            new WkFilterBarPage(),
            new WkCodeBlockPage(),
            new WkMarkdownViewPage(),
            new WkDiffViewerPage(),
            new WkJsonViewerPage(),
            new WkPropertyGridPage(),
            new WkMonthCalendarPage(),
            new WkSplitViewPage(),
            new WkSegmentedControlPage(),
            new WkTabsPage(),
            new WkBreadcrumbsPage(),
            new WkCarouselPage(),
            new WkDataTablePage(),
            new WkPaginationPage(),
            new WkTreeViewPage(),
            new WkDividerPage(),
            new WkRefreshViewPage(),
            new WkResponsivePage(),
            new WkWrapLayoutPage(),
            new WkActionBarPage(),
            new WkMasterDetailLayoutPage(),
            new WkKeyValueListPage(),
            new WkScreenAndSectionPage(),
            new WkActionMenuPage(),
            new WkContextMenuPage(),
            new WkCommandPalettePage(),
            new WkPopoverPage(),
            new WkConfirmPopoverPage(),
            new WkTooltipPage(),
            new WkRichTooltipPage(),
            new WkCoachmarkPage(),
            new WkDialogPage(),
            new WkBottomSheetPage(),
            new WkSideSheetPage(),
            new WkImageViewerPage(),
            new WkSnackbarPage(),
            new WkSparklinePage(),
            new WkBarChartPage(),
            new WkLineChartPage(),
            new WkDonutChartPage(),
            new WkCalendarHeatmapPage(),
            new WkGanttChartPage(),
            new FocusScrollDiagnosticsPage(),
        ];

        _searchField = new WkSearchField { Placeholder = "Filter controls..." };
        _searchField.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkSearchField.Text))
            {
                ApplySidebarFilter(_searchField.Text);
            }
        };
        _searchField.Completed += (_, _) =>
        {
            ISamplePage? first = _navGroups
                .SelectMany(static g => g.Items)
                .FirstOrDefault(static item => item.Button.IsVisible)
                .Page;
            if (first is not null)
            {
                NavigateTo(first.PageId);
            }
        };

        _themeButton = new WkButton
        {
            Text = "Switch to Dark",
            Variant = WkButtonVariant.Outlined,
            Size = WkSize.Small,
        };
        _themeButton.Clicked += (_, _) =>
        {
            AppTheme next = _getTheme() == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
            _setTheme(next);
            RefreshThemeState();
        };

        _themeToolbarItem = new ToolbarItem
        {
            Order = ToolbarItemOrder.Primary,
            Priority = 0,
            Text = "Dark",
            IconImageSource = CreateGlyphIcon(MaterialGlyphs.DarkMode),
        };
        _themeToolbarItem.Clicked += (_, _) =>
        {
            AppTheme next = _getTheme() == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
            _setTheme(next);
            RefreshThemeState();
        };
        ToolbarItems.Add(_themeToolbarItem);

        VerticalStackLayout navStack = new() { Spacing = Spacings.Space50 };
        string? lastCategory = null;
        List<(ISamplePage Page, WkButton Button)>? currentItems = null;
        foreach (ISamplePage page in _pages)
        {
            if (!string.Equals(lastCategory, page.Category, StringComparison.Ordinal))
            {
                lastCategory = page.Category;
                WkLabel categoryHeader = new()
                {
                    Text = page.Category.ToUpperInvariant(),
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                    Margin = new Thickness(
                        Spacings.Space100,
                        Spacings.Space150,
                        0.0,
                        Spacings.Space25
                    ),
                };
                navStack.Children.Add(categoryHeader);
                currentItems = [];
                _navGroups.Add((categoryHeader, currentItems));
            }

            string targetId = page.PageId;
            WkButton navButton = new()
            {
                Text = page.Title,
                Variant = WkButtonVariant.Ghost,
                Size = WkSize.Small,
                HorizontalOptions = LayoutOptions.Fill,
            };
            navButton.Clicked += (_, _) => NavigateTo(targetId);
            navStack.Children.Add(navButton);
            currentItems?.Add((page, navButton));
        }

        _emptySearchLabel = new WkLabel
        {
            Text = "No matching controls",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
            Margin = new Thickness(Spacings.Space100),
            IsVisible = false,
        };
        navStack.Children.Add(_emptySearchLabel);

        Border sidebar = new Border
        {
            WidthRequest = 240.0,
            StrokeThickness = ControlSizes.StrokeThin,
            Content = new Grid
            {
                RowDefinitions = GridRowsColumns.Rows.Define(GridLength.Auto, GridLength.Star),
                Padding = new Thickness(Spacings.Space150),
                RowSpacing = Spacings.Space100,
                Children =
                {
                    new VerticalStackLayout
                    {
                        Spacing = Spacings.Space100,
                        Children =
                        {
                            new WkLabel
                            {
                                Text = "Werk.UI.Maui Samples",
                                Variant = WkLabelVariant.TitleSmall,
                            },
                            _searchField,
                            _themeButton,
                            new WkDivider(),
                        },
                    }.Row(0),
                    new ScrollView { Content = navStack }.Row(1),
                },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLow),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );

        Content = new Grid
        {
            ColumnDefinitions = GridRowsColumns.Columns.Define(240.0, GridLength.Star),
            Children = { sidebar.Column(0), _hostSlot.Column(1) },
        }.DynamicResource(BackgroundColorProperty, ColorKeys.Surface);

        NavigateTo(_pages[0].PageId);
    }

    public IReadOnlyList<ISamplePage> Pages => _pages;
    public ISamplePage? ActivePage { get; private set; }

    public void NavigateTo(string pageId)
    {
        ISamplePage? target = _pages.FirstOrDefault(p =>
            string.Equals(p.PageId, pageId, StringComparison.OrdinalIgnoreCase)
        );
        if (target is null)
        {
            return;
        }

        ActivePage = target;
        Title = $"{target.Category} / {target.Title}";
        _hostSlot.Content = target.BuildContent();
        RefreshThemeState();
    }

    public void RefreshThemeState()
    {
        bool isDark = _getTheme() == AppTheme.Dark;
        _themeButton.Text = isDark ? "Switch to Light" : "Switch to Dark";
        _themeToolbarItem.Text = isDark ? "Light" : "Dark";
        _themeToolbarItem.IconImageSource = CreateGlyphIcon(
            isDark ? MaterialGlyphs.LightMode : MaterialGlyphs.DarkMode
        );
    }

    private static FontImageSource CreateGlyphIcon(string glyph)
    {
        return new FontImageSource
        {
            Glyph = glyph,
            FontFamily = FontNames.MaterialSymbolsRounded,
            Size = ControlSizes.IconMedium,
        }.DynamicResource(FontImageSource.ColorProperty, ColorKeys.OnSurface);
    }

    private void ApplySidebarFilter(string? query)
    {
        string trimmed = (query ?? string.Empty).Trim();
        bool hasQuery = !string.IsNullOrEmpty(trimmed);
        int totalMatched = 0;

        foreach ((WkLabel header, List<(ISamplePage Page, WkButton Button)> items) in _navGroups)
        {
            int groupMatched = 0;
            foreach ((ISamplePage page, WkButton button) in items)
            {
                bool matched =
                    !hasQuery
                    || page.Title.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
                    || page.Category.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
                    || page.PageId.Contains(trimmed, StringComparison.OrdinalIgnoreCase);
                button.IsVisible = matched;
                if (matched)
                {
                    groupMatched++;
                }
            }

            header.IsVisible = groupMatched > 0;
            totalMatched += groupMatched;
        }

        _emptySearchLabel.IsVisible = totalMatched == 0;
    }
}
