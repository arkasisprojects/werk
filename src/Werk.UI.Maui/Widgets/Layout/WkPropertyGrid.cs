using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Inputs;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Categorized, filterable key-value property inspector generating native Werk.UI.Maui editors (text, numeric, toggle, select, color, read-only) with responsive stacking on compact widths.
/// Use <see cref="WkKeyValueList"/> for strictly read-only summary rows.
/// </summary>
public sealed partial class WkPropertyGrid : ContentView
{
    private readonly WkSearchField _searchField;
    private readonly VerticalStackLayout _rowsStack = new() { Spacing = 0.0 };
    private readonly WkCollectionSubscription _itemsSubscription;
    private bool _lastCompact;

    /// <summary>
    /// Initializes a new instance of <see cref="WkPropertyGrid"/>.
    /// </summary>
    public WkPropertyGrid()
    {
        _searchField = new WkSearchField
        {
            Placeholder = WkUIStrings.Current.FilterPropertiesPlaceholder,
            Margin = new Thickness(Spacings.Space150, Spacings.Space100),
        };
        _searchField.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WkSearchField.Text))
            {
                Rebuild();
            }
        };

        Content = new Border
        {
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            Padding = Thickness.Zero,
            Content = new VerticalStackLayout
            {
                Spacing = 0.0,
                Children = { _searchField, new WkDivider(), _rowsStack },
            },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );

        _itemsSubscription = new(this, Rebuild);
        SizeChanged += (_, _) =>
        {
            bool compact = Width is > 0.0 and < WkBreakpoints.Medium;
            if (compact != _lastCompact)
            {
                _lastCompact = compact;
                Rebuild();
            }
        };
    }

    /// <summary>
    /// Occurs after an inline editor modifies the value of a <see cref="WkPropertyItem"/>.
    /// </summary>
    public event EventHandler<WkPropertyValueChangedEventArgs>? PropertyValueChanged;

    /// <summary>
    /// Gets or sets the property definitions rendered as categorized editor rows.
    /// </summary>
    /// <remarks>Consecutive items sharing the same <see cref="WkPropertyItem.Category"/> are grouped under a single uppercase section header.</remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkPropertyItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the property filter search field is visible. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowSearch { get; set; } = true;

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                Rebuild();
                break;
            case nameof(ShowSearch):
                _searchField.IsVisible = ShowSearch;
                break;
            case nameof(IsEnabled):
                _searchField.IsEnabled = IsEnabled;
                Rebuild();
                break;
        }
    }

    private static bool MatchesFilter(WkPropertyItem item, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        string trimmed = query.Trim();
        return item.Label.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            || (
                item.Category is not null
                && item.Category.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            )
            || (
                item.Description is not null
                && item.Description.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            );
    }

    private void Rebuild()
    {
        _rowsStack.Children.Clear();
        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        string query = _searchField.Text;
        string? lastCategory = null;
        bool compact = Width is > 0.0 and < WkBreakpoints.Medium;
        bool firstInSection = true;

        for (int i = 0; i < items.Count; i++)
        {
            WkPropertyItem item = items[i];
            if (!MatchesFilter(item, query))
            {
                continue;
            }

            if (
                !string.IsNullOrWhiteSpace(item.Category)
                && !string.Equals(lastCategory, item.Category, StringComparison.Ordinal)
            )
            {
                lastCategory = item.Category;
                Border catHeader = new Border
                {
                    StrokeThickness = ControlSizes.StrokeNone,
                    Padding = new Thickness(Spacings.Space150, Spacings.Space75),
                    Content = new WkLabel
                    {
                        Text = item.Category.ToUpperInvariant(),
                        Variant = WkLabelVariant.LabelSmall,
                        Tone = WkTone.Muted,
                    },
                }.DynamicResource(BackgroundColorProperty, ColorKeys.SurfaceContainer);
                if (_rowsStack.Children.Count > 0)
                {
                    _rowsStack.Children.Add(new WkDivider());
                }

                _rowsStack.Children.Add(catHeader);
                _rowsStack.Children.Add(new WkDivider());
                firstInSection = true;
            }

            if (!firstInSection)
            {
                _rowsStack.Children.Add(new WkDivider());
            }

            firstInSection = false;
            _rowsStack.Children.Add(BuildRow(item, compact));
        }
    }

    private View BuildRow(WkPropertyItem item, bool compact)
    {
        VerticalStackLayout labelBlock = new()
        {
            Spacing = 0.0,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new WkLabel
                {
                    Text = item.Label,
                    Variant = WkLabelVariant.LabelLarge,
                    IsEnabled = IsEnabled,
                },
            },
        };
        if (!string.IsNullOrWhiteSpace(item.Description))
        {
            labelBlock.Children.Add(
                new WkLabel
                {
                    Text = item.Description,
                    Variant = WkLabelVariant.BodySmall,
                    Tone = WkTone.Muted,
                    IsEnabled = IsEnabled,
                }
            );
        }

        View editor = BuildEditor(item);

        return compact
            ? new VerticalStackLayout
            {
                Spacing = Spacings.Space75,
                Padding = new Thickness(Spacings.Space150, Spacings.Space100),
                Children = { labelBlock, editor },
            }
            : new Grid
            {
                ColumnSpacing = Spacings.Space200,
                Padding = new Thickness(Spacings.Space150, Spacings.Space100),
                ColumnDefinitions = GridRowsColumns.Columns.Define(
                    new GridLength(0.42, GridUnitType.Star),
                    new GridLength(0.58, GridUnitType.Star)
                ),
                Children = { labelBlock.Column(0), editor.CenterVertical().Column(1) },
            };
    }

    private View BuildEditor(WkPropertyItem item)
    {
        switch (item.Kind)
        {
            case WkPropertyKind.Bool:
            {
                WkToggle toggle = new()
                {
                    IsToggled = item.Value is true,
                    IsEnabled = IsEnabled,
                    HorizontalOptions = LayoutOptions.End,
                };
                toggle.Toggled += (_, value) => RaiseChanged(item, value);
                return toggle;
            }
            case WkPropertyKind.Number:
            {
                double? numeric = item.Value switch
                {
                    double d => d,
                    int n => n,
                    float f => f,
                    decimal m => (double)m,
                    _ => null,
                };
                WkNumericField field = new()
                {
                    Value = numeric,
                    Minimum = item.Minimum ?? double.NegativeInfinity,
                    Maximum = item.Maximum ?? double.PositiveInfinity,
                    IsEnabled = IsEnabled,
                };
                field.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(WkNumericField.Value))
                    {
                        RaiseChanged(item, field.Value);
                    }
                };
                return field;
            }
            case WkPropertyKind.Choice:
            {
                IReadOnlyList<WkOption> options = item.Options ?? [];
                WkOption? current = null;
                string? currentStr = item.Value?.ToString();
                if (currentStr is not null)
                {
                    for (int i = 0; i < options.Count; i++)
                    {
                        if (string.Equals(options[i].Value, currentStr, StringComparison.Ordinal))
                        {
                            current = options[i];
                            break;
                        }
                    }
                }

                WkSelectField select = new()
                {
                    Items = options,
                    SelectedOption = current,
                    IsEnabled = IsEnabled,
                };
                select.SelectionChanged += (_, selected) => RaiseChanged(item, selected?.Value);
                return select;
            }
            case WkPropertyKind.Color:
            {
                WkColorPicker picker = new()
                {
                    SelectedColor = item.ColorValue ?? Colors.Transparent,
                    IsEnabled = IsEnabled,
                };
                picker.ColorChanged += (_, color) =>
                {
                    item.ColorValue = color;
                    RaiseChanged(item, color);
                };
                return picker;
            }
            case WkPropertyKind.ReadOnly:
                return new WkLabel
                {
                    Text = Convert.ToString(item.Value, CultureInfo.CurrentCulture) ?? "—",
                    Variant = WkLabelVariant.BodyMedium,
                    Tone = WkTone.Muted,
                    HorizontalTextAlignment = TextAlignment.Start,
                };
            default:
            {
                WkTextField textField = new()
                {
                    Text = item.Value?.ToString() ?? string.Empty,
                    IsEnabled = IsEnabled,
                };
                textField.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(WkTextField.Text))
                    {
                        RaiseChanged(item, textField.Text);
                    }
                };
                return textField;
            }
        }
    }

    private void RaiseChanged(WkPropertyItem item, object? newValue)
    {
        item.Value = newValue;
        PropertyValueChanged?.Invoke(
            this,
            new WkPropertyValueChangedEventArgs { Item = item, NewValue = newValue }
        );
    }
}
