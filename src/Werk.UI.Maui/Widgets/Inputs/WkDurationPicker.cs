using System;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Inline duration stepper picker editing a <see cref="TimeSpan"/> across optional days, hours, minutes, and optional seconds columns with min/max clamping.
/// Use <see cref="WkTimeField"/> for wall-clock times of day.
/// </summary>
public sealed partial class WkDurationPicker : ContentView
{
    private const double BoxWidth = 60.0;
    private const double BoxHeight = 46.0;

    private readonly WkLabel _headerLabel;
    private readonly WkWrapLayout _wrap;
    private readonly WkLabel _assistiveLabel;
    private readonly VerticalStackLayout _daysCol;
    private readonly VerticalStackLayout _secondsCol;
    private readonly WkBorderlessEntry _daysEntry;
    private readonly WkBorderlessEntry _hoursEntry;
    private readonly WkBorderlessEntry _minutesEntry;
    private readonly WkBorderlessEntry _secondsEntry;
    private bool _syncing;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkDurationPicker"/> class.
    /// </summary>
    public WkDurationPicker()
    {
        _headerLabel = new WkLabel { Variant = WkLabelVariant.LabelLarge, IsVisible = false };
        _assistiveLabel = new WkLabel
        {
            Variant = WkLabelVariant.BodySmall,
            IsVisible = false,
        }.Margins(left: Spacings.Space50);

        _daysCol = BuildColumn(
            WkUIStrings.Current.Days,
            out _daysEntry,
            () => Adjust(TimeSpan.FromDays(1)),
            () => Adjust(TimeSpan.FromDays(-1))
        );
        VerticalStackLayout hoursCol = BuildColumn(
            WkUIStrings.Current.Hours,
            out _hoursEntry,
            () => Adjust(TimeSpan.FromHours(1)),
            () => Adjust(TimeSpan.FromHours(-1))
        );
        VerticalStackLayout minutesCol = BuildColumn(
            WkUIStrings.Current.Minutes,
            out _minutesEntry,
            () => Adjust(TimeSpan.FromMinutes(1)),
            () => Adjust(TimeSpan.FromMinutes(-1))
        );
        _secondsCol = BuildColumn(
            WkUIStrings.Current.Seconds,
            out _secondsEntry,
            () => Adjust(TimeSpan.FromSeconds(1)),
            () => Adjust(TimeSpan.FromSeconds(-1))
        );

        _wrap = new WkWrapLayout
        {
            HorizontalSpacing = Spacings.Space150,
            VerticalSpacing = Spacings.Space100,
            Children = { _daysCol, hoursCol, minutesCol, _secondsCol },
        };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space75,
            Children = { _headerLabel, _wrap, _assistiveLabel },
        };

        WireEntry(_daysEntry);
        WireEntry(_hoursEntry);
        WireEntry(_minutesEntry);
        WireEntry(_secondsEntry);
        _daysCol.IsVisible = ShowDays;
        _secondsCol.IsVisible = ShowSeconds;
        SyncEntries();
        UpdateAssistiveText();
    }

    /// <summary>
    /// Occurs when <see cref="Value"/> changes.
    /// </summary>
    public event EventHandler<TimeSpan>? DurationChanged;

    /// <summary>
    /// Gets or sets the header label displayed above the duration stepper columns.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the selected duration value.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Clamped between <see cref="Minimum"/> and <see cref="Maximum"/> (normalized if inverted).
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial TimeSpan Value { get; set; }

    /// <summary>
    /// Gets or sets the inclusive minimum allowed duration. Defaults to <see cref="TimeSpan.Zero"/>.
    /// </summary>
    [BindableProperty]
    public partial TimeSpan Minimum { get; set; } = TimeSpan.Zero;

    /// <summary>
    /// Gets or sets the inclusive maximum allowed duration. Defaults to 30 days.
    /// </summary>
    [BindableProperty]
    public partial TimeSpan Maximum { get; set; } = TimeSpan.FromDays(30);

    /// <summary>
    /// Gets or sets a value indicating whether the days column is shown.
    /// </summary>
    /// <remarks>
    /// When <see langword="false"/>, the hours column displays total whole hours (<see cref="TimeSpan.TotalHours"/> floored).
    /// </remarks>
    [BindableProperty]
    public partial bool ShowDays { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the seconds column is shown. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool ShowSeconds { get; set; } = true;

    /// <summary>
    /// Gets or sets optional helper text displayed beneath the stepper columns when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets validation error text displayed beneath the stepper columns when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the control displays an error state on its supporting text.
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
            case nameof(Value):
                if (!_syncing)
                {
                    TimeSpan clamped = Clamp(Value);
                    if (clamped != Value)
                    {
                        using (new WkSyncScope(ref _syncing))
                        {
                            Value = clamped;
                        }
                    }

                    SyncEntries();
                    DurationChanged?.Invoke(this, Value);
                }

                break;
            case nameof(Minimum):
            case nameof(Maximum):
                Commit(Value);
                break;
            case nameof(ShowDays):
                _daysCol.IsVisible = ShowDays;
                SyncEntries();
                break;
            case nameof(ShowSeconds):
                _secondsCol.IsVisible = ShowSeconds;
                SyncEntries();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
            case nameof(HasError):
                UpdateAssistiveText();
                break;
            case nameof(IsEnabled):
                _headerLabel.IsEnabled = IsEnabled;
                _assistiveLabel.IsEnabled = IsEnabled;
                _wrap.IsEnabled = IsEnabled;
                _wrap.Opacity = IsEnabled ? 1.0 : StateOpacities.DisabledContent;
                break;
        }
    }

    private static int ParseOrZero(string? text)
    {
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? Math.Max(0, value)
            : 0;
    }

    private static VerticalStackLayout BuildColumn(
        string label,
        out WkBorderlessEntry entry,
        Action onUp,
        Action onDown
    )
    {
        entry = new WkBorderlessEntry
        {
            Keyboard = Keyboard.Numeric,
            ClearButtonVisibility = ClearButtonVisibility.Never,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            MaxLength = 3,
        }.Fill();
        Theme.Typography.TitleMedium.ApplyTo(entry);
        WkAccessibility.SetSemantics(entry, label);

        WkBorderlessEntry capturedEntry = entry;
        Border strokeBorder = new Border
        {
            InputTransparent = true,
            StrokeThickness = ControlSizes.StrokeThin,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(CornerRadii.Small) },
        }.DynamicResources(
            (BackgroundColorProperty, ColorKeys.SurfaceContainerLowest),
            (Border.StrokeProperty, ColorKeys.OutlineVariant)
        );
        WkAccessibility.SetDecorative(strokeBorder);
        capturedEntry.Focused += (_, _) =>
            WkToneResources.SetDynamicStroke(
                strokeBorder,
                ColorKeys.Primary,
                ControlSizes.StrokeMedium
            );
        capturedEntry.Unfocused += (_, _) =>
            WkToneResources.SetDynamicStroke(strokeBorder, ColorKeys.OutlineVariant);
        Grid box = new Grid { Children = { strokeBorder, capturedEntry } }.Size(
            BoxWidth,
            BoxHeight
        );

        WkIconButton up = new()
        {
            Glyph = MaterialGlyphs.KeyboardArrowUp,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        up.Clicked += (_, _) => onUp();

        WkIconButton down = new()
        {
            Glyph = MaterialGlyphs.KeyboardArrowDown,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        down.Clicked += (_, _) => onDown();

        return new VerticalStackLayout
        {
            Spacing = Spacings.Space25,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                up.CenterHorizontal(),
                box,
                down.CenterHorizontal(),
                new WkLabel
                {
                    Text = label,
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                    HorizontalTextAlignment = TextAlignment.Center,
                },
            },
        };
    }

    private void WireEntry(WkBorderlessEntry entry)
    {
        entry.Unfocused += (_, _) => CommitFromEntries();
        entry.Completed += (_, _) => CommitFromEntries();
    }

    private void Adjust(TimeSpan delta)
    {
        if (!IsEnabled)
        {
            return;
        }

        Commit(Value + delta);
    }

    private void CommitFromEntries()
    {
        if (_syncing || !IsEnabled)
        {
            return;
        }

        int days = ShowDays ? ParseOrZero(_daysEntry.Text) : 0;
        int hours = ParseOrZero(_hoursEntry.Text);
        int minutes = ParseOrZero(_minutesEntry.Text);
        int seconds = ShowSeconds ? ParseOrZero(_secondsEntry.Text) : 0;
        Commit(new TimeSpan(days, hours, minutes, seconds));
    }

    private void Commit(TimeSpan candidate)
    {
        TimeSpan clamped = Clamp(candidate);
        bool changed = clamped != Value;
        using (new WkSyncScope(ref _syncing))
        {
            Value = clamped;
            SyncEntries();
        }

        if (changed)
        {
            DurationChanged?.Invoke(this, clamped);
        }
    }

    private TimeSpan Clamp(TimeSpan candidate)
    {
        TimeSpan lo = Minimum <= Maximum ? Minimum : Maximum;
        TimeSpan hi = Minimum <= Maximum ? Maximum : Minimum;
        return candidate < lo ? lo
            : candidate > hi ? hi
            : candidate;
    }

    private void SyncEntries()
    {
        using (new WkSyncScope(ref _syncing))
        {
            int days = ShowDays ? Value.Days : 0;
            int hours = ShowDays ? Value.Hours : (int)Math.Floor(Value.TotalHours);
            _daysEntry.Text = days.ToString("00", CultureInfo.InvariantCulture);
            _hoursEntry.Text = hours.ToString("00", CultureInfo.InvariantCulture);
            _minutesEntry.Text = Value.Minutes.ToString("00", CultureInfo.InvariantCulture);
            _secondsEntry.Text = Value.Seconds.ToString("00", CultureInfo.InvariantCulture);
        }
    }

    private void UpdateAssistiveText()
    {
        WkFieldChrome.ApplySupportingText(_assistiveLabel, HasError, ErrorText, HelperText);
    }
}
