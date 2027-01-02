using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Wrapping group of single- or multi-select toggle buttons styled with Material Design 3 <c>SecondaryContainer</c> fills and outlined unselected pills.
/// Use <see cref="WkSegmentedControl"/> for equal-width connected segments and <see cref="WkCheckBoxGroup"/> for vertical form checklists.
/// </summary>
public sealed partial class WkToggleButtonGroup : ContentView
{
    private readonly List<ButtonSlot> _slots = [];
    private readonly WkLabel _headerLabel;
    private readonly WkWrapLayout _wrapLayout;
    private readonly WkLabel _assistiveLabel;
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly WkCollectionSubscription _selectedSubscription;
    private bool _syncingSelection;

    /// <summary>
    /// Initializes a new instance of <see cref="WkToggleButtonGroup"/>.
    /// </summary>
    public WkToggleButtonGroup()
    {
        _wrapLayout = new()
        {
            HorizontalSpacing = Spacings.Space100,
            VerticalSpacing = Spacings.Space100,
        };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space50,
            Children =
            {
                new WkLabel { Variant = WkLabelVariant.LabelLarge }
                    .IsVisible(false)
                    .Assign(out _headerLabel),
                _wrapLayout,
                new WkLabel { Variant = WkLabelVariant.BodySmall }
                    .Margins(left: Spacings.Space50)
                    .IsVisible(false)
                    .Assign(out _assistiveLabel),
            },
        };

        _itemsSubscription = new(this, RebuildButtons);
        _selectedSubscription = new(this, SyncSelection);
        UpdateAssistiveText();
    }

    /// <summary>
    /// Occurs whenever <see cref="SelectedValues"/> changes due to a user tap or external assignment, passing an empty list when <see cref="SelectedValues"/> is <see langword="null"/>.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>? SelectionChanged;

    /// <summary>
    /// Gets or sets the optional header label displayed above the button group.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the option items rendered as toggle buttons.
    /// </summary>
    /// <remarks>
    /// Observes <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> notifications when supported by the supplied collection.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkToggleButtonItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the list of currently selected <see cref="WkToggleButtonItem.Value"/> identifiers.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default, compares values using <see cref="StringComparer.Ordinal"/>, and observes <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> notifications when supported.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<string>? SelectedValues { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether multiple buttons can remain selected simultaneously.
    /// </summary>
    /// <remarks>
    /// Changing this property from <see langword="true"/> to <see langword="false"/> applies to subsequent taps and does not truncate existing entries in <see cref="SelectedValues"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool AllowMultiple { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether tapping the last selected button clears the selection.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>. When <see langword="false"/>, user taps cannot leave the selection empty.
    /// </remarks>
    [BindableProperty]
    public partial bool AllowEmptySelection { get; set; } = true;

    /// <summary>
    /// Gets or sets optional helper text displayed below the group when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets optional validation error text displayed below the group when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether unselected buttons use error border styling and <see cref="ErrorText"/> is shown.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
                _headerLabel.Text = Label ?? string.Empty;
                _headerLabel.IsVisible = !string.IsNullOrWhiteSpace(Label);
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildButtons();
                break;
            case nameof(SelectedValues):
                _selectedSubscription.Set(SelectedValues);
                SyncSelection();
                if (!_syncingSelection)
                {
                    SelectionChanged?.Invoke(this, SelectedValues ?? []);
                }

                break;
            case nameof(AllowMultiple):
            case nameof(HasError):
            case nameof(IsEnabled):
                _headerLabel.IsEnabled = IsEnabled;
                _assistiveLabel.IsEnabled = IsEnabled;
                SyncSelection();
                UpdateAssistiveText();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
                UpdateAssistiveText();
                break;
        }
    }

    private void RebuildButtons()
    {
        _wrapLayout.Children.Clear();
        _slots.Clear();

        if (Items is not { Count: > 0 } items)
        {
            return;
        }

        double minHeight = WkFieldChrome.DefaultSingleLineHeight;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is not { } item)
            {
                continue;
            }

            WkIcon icon = new()
            {
                Glyph = item.Glyph ?? string.Empty,
                Size = WkSize.Small,
                IsVisible = !string.IsNullOrEmpty(item.Glyph),
                InputTransparent = true,
            };
            WkLabel label = new()
            {
                Text = item.Label,
                Variant = WkLabelVariant.LabelLarge,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
                InputTransparent = true,
            };
            BoxView stateLayer = new BoxView { InputTransparent = true, Opacity = 0.0 }.Fill();

            HorizontalStackLayout content = new()
            {
                Spacing = !string.IsNullOrEmpty(item.Glyph) ? Spacings.Space100 : 0.0,
                Padding = new Thickness(Spacings.Space200, 0.0),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Children = { icon.CenterVertical(), label.CenterVertical() },
            };

            SfEffectsView effects = WkToneResources.CreateEffectsView(
                new Grid { Children = { stateLayer, content } },
                ColorKeys.OnSurface
            );
            effects.TouchUp += (_, _) => OnToggleClicked(item);

            Border container = new Border
            {
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Medium),
                },
                MinimumHeightRequest = minHeight,
                Content = effects,
            }.Padding(0);

            ButtonSlot slot = new(item, container, effects, stateLayer, icon, label);
            WkPointerState pointer = new(container, () => UpdateSlotVisuals(slot));
            slot.Pointer = pointer;

            WkAccessibility.SetDecorative(stateLayer);
            WkAccessibility.SetDecorative(icon);
            WkAccessibility.SetDecorative(label);
            _slots.Add(slot);
            _wrapLayout.Children.Add(container);
        }

        SyncSelection();
    }

    private void OnToggleClicked(WkToggleButtonItem item)
    {
        if (!IsEnabled || !item.IsEnabled)
        {
            return;
        }

        HashSet<string> selected = BuildSelectedSet();
        bool isSelected = selected.Contains(item.Value);
        List<string> next = [];

        if (AllowMultiple)
        {
            if (isSelected)
            {
                if (!AllowEmptySelection && selected.Count <= 1)
                {
                    return;
                }

                _ = selected.Remove(item.Value);
            }
            else
            {
                _ = selected.Add(item.Value);
            }

            foreach (ButtonSlot slot in _slots)
            {
                if (selected.Contains(slot.Item.Value))
                {
                    next.Add(slot.Item.Value);
                }
            }
        }
        else if (isSelected)
        {
            if (!AllowEmptySelection)
            {
                return;
            }
        }
        else
        {
            next.Add(item.Value);
        }

        using (new WkSyncScope(ref _syncingSelection))
        {
            SelectedValues = next;
        }

        SyncSelection();
        SelectionChanged?.Invoke(this, next);
    }

    private HashSet<string> BuildSelectedSet()
    {
        HashSet<string> set = [];
        if (SelectedValues is not { Count: > 0 } values)
        {
            return set;
        }

        for (int i = 0; i < values.Count; i++)
        {
            if (values[i] is { } value)
            {
                _ = set.Add(value);
            }
        }

        return set;
    }

    private void SyncSelection()
    {
        HashSet<string> selected = BuildSelectedSet();
        foreach (ButtonSlot slot in _slots)
        {
            slot.IsSelected = selected.Contains(slot.Item.Value);
            UpdateSlotVisuals(slot);
        }
    }

    private void UpdateSlotVisuals(ButtonSlot slot)
    {
        bool effectiveEnabled = IsEnabled && slot.Item.IsEnabled;
        if (!effectiveEnabled)
        {
            slot.Pointer?.Reset();
        }

        WkToneResources.SetInteractive(slot.Effects, effectiveEnabled);

        if (!effectiveEnabled)
        {
            WkToneResources.SetDynamicBackground(
                slot.Container,
                slot.IsSelected ? ColorKeys.OnSurfaceDisabledContainer : null
            );
            WkToneResources.SetDynamicStroke(
                slot.Container,
                slot.IsSelected ? null : ColorKeys.OutlineDisabled
            );
            slot.Label.CustomColorKey = ColorKeys.OnSurfaceDisabled;
            slot.Icon.CustomColorKey = ColorKeys.OnSurfaceDisabled;
            slot.StateLayer.Opacity = 0.0;
        }
        else if (slot.IsSelected)
        {
            WkToneResources.SetDynamicBackground(slot.Container, ColorKeys.SecondaryContainer);
            WkToneResources.SetDynamicStroke(slot.Container, null);
            slot.Label.CustomColorKey = ColorKeys.OnSecondaryContainer;
            slot.Icon.CustomColorKey = ColorKeys.OnSecondaryContainer;
            slot.StateLayer.SetDynamicResource(
                BoxView.ColorProperty,
                ColorKeys.OnSecondaryContainer
            );
            _ = WkToneResources.ApplyEffectsBrushes(slot.Effects, ColorKeys.OnSecondaryContainer);
            slot.StateLayer.Opacity = slot.Pointer?.ResolveOpacity(true) ?? 0.0;
        }
        else
        {
            string strokeKey =
                HasError ? ColorKeys.Error
                : slot.Pointer is { IsHovered: true } ? ColorKeys.Outline
                : ColorKeys.OutlineVariant;
            WkToneResources.SetDynamicBackground(slot.Container, null);
            WkToneResources.SetDynamicStroke(slot.Container, strokeKey);
            slot.Label.CustomColorKey = ColorKeys.OnSurface;
            slot.Icon.CustomColorKey = ColorKeys.OnSurfaceVariant;
            slot.StateLayer.SetDynamicResource(BoxView.ColorProperty, ColorKeys.OnSurface);
            _ = WkToneResources.ApplyEffectsBrushes(slot.Effects, ColorKeys.OnSurface);
            slot.StateLayer.Opacity = slot.Pointer?.ResolveOpacity(true) ?? 0.0;
        }

        WkAccessibility.SetSemantics(
            slot.Effects,
            slot.IsSelected ? $"{slot.Item.Label}, {WkUIStrings.Current.Selected}" : slot.Item.Label
        );
    }

    private void UpdateAssistiveText()
    {
        WkFieldChrome.ApplySupportingText(_assistiveLabel, HasError, ErrorText, HelperText);
    }
}
