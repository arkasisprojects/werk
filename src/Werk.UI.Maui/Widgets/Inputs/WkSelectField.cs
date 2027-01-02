using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Form dropdown field that opens a modal single- or multi-select option list built from <see cref="WkOption"/> items with optional live search filtering.
/// Use <see cref="WkRadioGroup"/> when only a few options should stay visible inline, or <see cref="WkComboBox"/> for inline editable autocomplete.
/// </summary>
public sealed partial class WkSelectField : ContentView
{
    private readonly WkPickerFieldShell _shell;
    private readonly WkPopupHost _popupHost;
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly WkCollectionSubscription _selectedOptionsSubscription;

    /// <summary>
    /// Initializes a new instance of <see cref="WkSelectField"/>.
    /// </summary>
    public WkSelectField()
    {
        _shell = new(this, MaterialGlyphs.KeyboardArrowDown, onTapped: () =>
        {
            if (Items is { Count: > 0 })
            {
                IsPickerOpen = true;
            }
        });
        _popupHost = WkPopupHost.CreatePicker(
            this,
            _shell,
            () => IsPickerOpen,
            value => IsPickerOpen = value,
            BuildPopupContent,
            canOpen: () => IsEnabled && Items is { Count: > 0 }
        );
        _itemsSubscription = new(this, OnItemsChanged);
        _selectedOptionsSubscription = new(this, UpdateDisplay);

        Content = _shell;

        UpdateDisplay();
        UpdateBorderState();
        _shell.SetSupportingText(HasError, ErrorText, HelperText);
    }

    /// <summary>
    /// Occurs whenever <see cref="SelectedOption"/> changes.
    /// </summary>
    public event EventHandler<WkOption?>? SelectionChanged;

    /// <summary>
    /// Occurs whenever <see cref="SelectedOptions"/> changes, passing an empty list when <see cref="SelectedOptions"/> is <see langword="null"/>.
    /// </summary>
    public event EventHandler<IReadOnlyList<WkOption>>? SelectedOptionsChanged;

    /// <summary>
    /// Gets or sets the optional field label displayed above the selector chrome and used as the popup title when non-empty.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field label displays a required indicator.
    /// </summary>
    [BindableProperty]
    public partial bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets optional tooltip text displayed from the field label chrome.
    /// </summary>
    [BindableProperty]
    public partial string? LabelTooltip { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text displayed when no option is selected, and used as the fallback popup title when <see cref="Label"/> is blank.
    /// </summary>
    [BindableProperty]
    public partial string Placeholder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the selectable options displayed in the modal popup.
    /// </summary>
    /// <remarks>
    /// Observes <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> notifications when supported.
    /// The popup cannot open while this list is <see langword="null"/> or empty.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkOption>? Items { get; set; }

    /// <summary>
    /// Gets or sets the active option in single-selection mode.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Options are matched by <see cref="WkOption.Value"/> using <see cref="StringComparison.Ordinal"/>.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial WkOption? SelectedOption { get; set; }

    /// <summary>
    /// Gets or sets the committed options in multi-selection mode.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and observes <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> notifications when supported.
    /// In the popup, changes remain in a draft list until the confirm action is tapped.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<WkOption>? SelectedOptions { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether multiple options can be checked and confirmed together.
    /// </summary>
    /// <remarks>
    /// When <see langword="true"/>, the field displays the labels of <see cref="SelectedOptions"/> separated by <c>", "</c>.
    /// </remarks>
    [BindableProperty]
    public partial bool AllowMultiple { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a <see cref="WkSearchField"/> is shown inside the popup to filter <see cref="Items"/>.
    /// </summary>
    [BindableProperty]
    public partial bool IsSearchable { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text for the popup search field when <see cref="IsSearchable"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string SearchPlaceholder { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional text displayed inside the popup when no options match the current filter.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, a localized empty-state message is shown instead.
    /// </remarks>
    [BindableProperty]
    public partial string? EmptyText { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed below the field when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets optional validation error text displayed below the field when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field displays error styling and shows <see cref="ErrorText"/>.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the selection popup is currently open.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Automatically closes if the control is disabled or <see cref="Items"/> becomes empty.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsPickerOpen { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
            case nameof(IsRequired):
            case nameof(LabelTooltip):
                _shell.SetLabel(Label, IsRequired, LabelTooltip);
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                OnItemsChanged();
                break;
            case nameof(Placeholder):
                UpdateDisplay();
                break;
            case nameof(SelectedOption):
                UpdateDisplay();
                RefreshOpenPopup();
                SelectionChanged?.Invoke(this, SelectedOption);
                break;
            case nameof(SelectedOptions):
                _selectedOptionsSubscription.Set(SelectedOptions);
                UpdateDisplay();
                RefreshOpenPopup();
                SelectedOptionsChanged?.Invoke(this, SelectedOptions ?? []);
                break;
            case nameof(AllowMultiple):
                UpdateDisplay();
                RefreshOpenPopup();
                break;
            case nameof(IsSearchable):
            case nameof(SearchPlaceholder):
                RefreshOpenPopup();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
                _shell.SetSupportingText(HasError, ErrorText, HelperText);
                break;
            case nameof(HasError):
                UpdateBorderState();
                _shell.SetSupportingText(HasError, ErrorText, HelperText);
                break;
            case nameof(IsPickerOpen):
                _popupHost.HandleOpenChanged(IsPickerOpen);
                break;
            case nameof(IsEnabled):
                UpdateBorderState();
                if (!IsEnabled && IsPickerOpen)
                {
                    _popupHost.Close();
                }

                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    _shell.RefreshSemantics();
                }

                break;
        }
    }

    private static bool ContainsOptionValue(List<WkOption>? options, string value)
    {
        if (options is null)
        {
            return false;
        }

        for (int i = 0; i < options.Count; i++)
        {
            if (
                options[i] is { } option
                && string.Equals(option.Value, value, StringComparison.Ordinal)
            )
            {
                return true;
            }
        }

        return false;
    }

    private void OnItemsChanged()
    {
        UpdateBorderState();
        RefreshOpenPopup();
    }

    private VerticalStackLayout BuildPopupContent()
    {
        VerticalStackLayout rowsStack = new() { Spacing = 0.0 };
        Border rowsBorder = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
            Padding = Thickness.Zero,
            Content = rowsStack,
        }.DynamicResources(
            (VisualElement.BackgroundColorProperty, ColorKeys.SurfaceContainer),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        List<WkOption> draftSelection = SelectedOptions is not null ? [.. SelectedOptions] : [];
        List<(WkOption Option, WkIcon Icon)> multiRowIcons = [];

        void RefreshMultiRowIcons()
        {
            for (int i = 0; i < multiRowIcons.Count; i++)
            {
                (WkOption option, WkIcon icon) = multiRowIcons[i];
                bool selected = ContainsOptionValue(draftSelection, option.Value);
                icon.Glyph = selected
                    ? MaterialGlyphs.CheckBox
                    : MaterialGlyphs.CheckBoxOutlineBlank;
                icon.Tone = selected ? WkTone.Primary : WkTone.Muted;
            }
        }

        void PopulateRows(string? query)
        {
            rowsStack.Children.Clear();
            multiRowIcons.Clear();

            if (Items is null)
            {
                return;
            }

            int added = 0;
            foreach (WkOption option in Items)
            {
                if (!option.MatchesQuery(query))
                {
                    continue;
                }

                if (added > 0)
                {
                    rowsStack.Children.Add(new WkDivider());
                }

                added++;
                WkOption captured = option;
                View? trailingContent;

                if (AllowMultiple)
                {
                    bool isSelected = ContainsOptionValue(draftSelection, captured.Value);
                    WkIcon multiIcon = new WkIcon
                    {
                        Glyph = isSelected
                            ? MaterialGlyphs.CheckBox
                            : MaterialGlyphs.CheckBoxOutlineBlank,
                        Size = WkSize.Small,
                        Tone = isSelected ? WkTone.Primary : WkTone.Muted,
                    }.CenterVertical();
                    WkAccessibility.SetDecorative(multiIcon);
                    multiRowIcons.Add((captured, multiIcon));
                    trailingContent = multiIcon;
                }
                else
                {
                    bool isSelected =
                        SelectedOption is not null
                        && string.Equals(
                            SelectedOption.Value,
                            captured.Value,
                            StringComparison.Ordinal
                        );
                    if (isSelected)
                    {
                        WkIcon singleIcon = new WkIcon
                        {
                            Glyph = MaterialGlyphs.Check,
                            Size = WkSize.Small,
                            Tone = WkTone.Primary,
                        }.CenterVertical();
                        WkAccessibility.SetDecorative(singleIcon);
                        trailingContent = singleIcon;
                    }
                    else
                    {
                        trailingContent = null;
                    }
                }

                WkListRow listRow = new()
                {
                    Title = captured.Label,
                    Subtitle = captured.Subtitle,
                    LeadingGlyph = captured.Glyph,
                    TrailingContent = trailingContent,
                };
                listRow.Clicked += (_, _) =>
                {
                    if (!IsEnabled)
                    {
                        return;
                    }

                    if (AllowMultiple)
                    {
                        bool removed = false;
                        for (int i = draftSelection.Count - 1; i >= 0; i--)
                        {
                            if (
                                string.Equals(
                                    draftSelection[i].Value,
                                    captured.Value,
                                    StringComparison.Ordinal
                                )
                            )
                            {
                                draftSelection.RemoveAt(i);
                                removed = true;
                            }
                        }

                        if (!removed)
                        {
                            draftSelection.Add(captured);
                        }

                        RefreshMultiRowIcons();
                    }
                    else
                    {
                        SelectedOption = captured;
                        _popupHost.Close();
                    }
                };
                rowsStack.Children.Add(listRow);
            }

            if (added == 0)
            {
                rowsStack.Children.Add(
                    new WkLabel
                    {
                        Text = EmptyText ?? WkUIStrings.Current.NoMatchesFound,
                        Variant = WkLabelVariant.BodySmall,
                        Tone = WkTone.Muted,
                        HorizontalTextAlignment = TextAlignment.Center,
                    }
                        .Padding(Spacings.Space200)
                        .Center()
                );
            }
        }

        PopulateRows(null);

        ScrollView scrollView = new()
        {
            MaximumHeightRequest = WkPopupFactory.ResolveResponsiveHeight(
                WkPopupFactory.ScrollMaxHeight
            ),
            Content = rowsBorder,
        };

        View body;
        if (IsSearchable)
        {
            WkSearchField searchField = new() { Placeholder = SearchPlaceholder ?? string.Empty };
            searchField.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(WkSearchField.Text))
                {
                    PopulateRows(searchField.Text);
                }
            };
            body = new VerticalStackLayout
            {
                Spacing = Spacings.Space100,
                Children = { searchField, scrollView },
            };
        }
        else
        {
            body = scrollView;
        }

        View? extraHeaderAction = null;
        if (AllowMultiple)
        {
            extraHeaderAction = WkPopupFactory.CreateConfirmButton(() =>
            {
                if (IsEnabled)
                {
                    SelectedOptions = draftSelection.AsReadOnly();
                }

                _popupHost.Close();
            });
        }

        return WkPopupFactory.CreatePickerPopupContainer(
            string.IsNullOrWhiteSpace(Label) ? Placeholder : Label,
            body,
            _popupHost.Close,
            Spacings.Space150,
            extraHeaderAction
        );
    }

    private void RefreshOpenPopup()
    {
        if (!IsPickerOpen)
        {
            return;
        }

        if (Items is not { Count: > 0 })
        {
            _popupHost.Close();
        }
        else
        {
            _popupHost.Refresh();
        }
    }

    private void UpdateDisplay()
    {
        string? display = null;
        if (AllowMultiple)
        {
            if (SelectedOptions is { Count: > 0 } selected)
            {
                List<string> labels = [];
                for (int i = 0; i < selected.Count; i++)
                {
                    if (selected[i] is { } option)
                    {
                        labels.Add(option.Label);
                    }
                }

                display = labels.Count > 0 ? string.Join(", ", labels) : null;
            }
        }
        else
        {
            display = SelectedOption?.Label;
        }

        _shell.SetDisplay(display, Placeholder);
    }

    private void UpdateBorderState()
    {
        _shell.ApplyState(IsEnabled, HasError, canTap: Items is { Count: > 0 });
    }
}
