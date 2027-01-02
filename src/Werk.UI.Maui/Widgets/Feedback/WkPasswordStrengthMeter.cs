using System;
using System.Collections.Generic;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Four-segment Material Design 3 password strength meter with live rule checklist, localized strength rating, and read-only <see cref="Score"/> (<c>0</c>–<c>4</c>).
/// Pair directly beneath a <see cref="Inputs.WkTextField"/> with <c>IsPassword = true</c>.
/// </summary>
public sealed partial class WkPasswordStrengthMeter : ContentView
{
    private const int SegmentCount = 4;
    private const double SegmentHeight = 6.0;

    private readonly Border[] _segments = new Border[SegmentCount];
    private readonly WkLabel _strengthLabel;
    private readonly VerticalStackLayout _rulesStack = new() { Spacing = Spacings.Space50 };
    private readonly WkCollectionSubscription _rulesSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkPasswordStrengthMeter"/> class.
    /// </summary>
    public WkPasswordStrengthMeter()
    {
        Grid barsGrid = new()
        {
            ColumnSpacing = Spacings.Space50,
            ColumnDefinitions = GridRowsColumns.Columns.Define(
                GridLength.Star,
                GridLength.Star,
                GridLength.Star,
                GridLength.Star
            ),
        };
        for (int i = 0; i < SegmentCount; i++)
        {
            Border seg = new()
            {
                HeightRequest = SegmentHeight,
                StrokeThickness = ControlSizes.StrokeNone,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Full),
                },
            };
            _segments[i] = seg;
            barsGrid.Children.Add(seg.Column(i));
        }

        _strengthLabel = new WkLabel
        {
            Variant = WkLabelVariant.LabelMedium,
            HorizontalTextAlignment = TextAlignment.End,
        };

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space75,
            Children =
            {
                new Grid
                {
                    ColumnSpacing = Spacings.Space100,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        GridLength.Star,
                        GridLength.Auto
                    ),
                    Children = { barsGrid.CenterVertical().Column(0), _strengthLabel.Column(1) },
                },
                _rulesStack,
            },
        };

        _rulesSubscription = new(this, Evaluate);
        Evaluate();
    }

    /// <summary>
    /// Occurs whenever <see cref="Score"/> changes after re-evaluating the active password rules.
    /// </summary>
    public event EventHandler<int>? ScoreChanged;

    /// <summary>
    /// Gets or sets the password string evaluated against the active rule set.
    /// </summary>
    [BindableProperty]
    public partial string? Password { get; set; }

    /// <summary>
    /// Gets or sets the minimum length used by the default rule set when <see cref="Rules"/> is null or empty.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>8</c> and is clamped to at least <c>1</c>.
    /// </remarks>
    [BindableProperty]
    public partial int MinLength { get; set; } = 8;

    /// <summary>
    /// Gets or sets a custom list of password rules overriding the default five-rule set (minimum length, uppercase, lowercase, digit, and symbol).
    /// </summary>
    /// <remarks>
    /// Re-evaluates when replaced or when the underlying collection raises change notifications.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkPasswordRule>? Rules { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the per-rule checklist is displayed beneath the strength bar.
    /// </summary>
    /// <remarks>
    /// Defaults to <see langword="true"/>.
    /// </remarks>
    [BindableProperty]
    public partial bool ShowRules { get; set; } = true;

    /// <summary>
    /// Gets the evaluated strength score from <c>0</c> (empty input or no rules) through <c>4</c> (strong).
    /// </summary>
    /// <remarks>
    /// Non-empty passwords passing at least one rule produce a minimum score of <c>1</c>.
    /// </remarks>
    public int Score { get; private set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Rules):
                _rulesSubscription.Set(Rules);
                Evaluate();
                break;
            case nameof(Password):
            case nameof(MinLength):
            case nameof(ShowRules):
            case nameof(IsEnabled):
                Evaluate();
                break;
        }
    }

    private static bool ContainsUpper(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsUpper(value[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsLower(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsLower(value[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsDigit(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsDigit(value[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsSymbol(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsLetterOrDigit(value[i]) && !char.IsWhiteSpace(value[i]))
            {
                return true;
            }
        }

        return false;
    }

    private IReadOnlyList<WkPasswordRule> ResolveEffectiveRules()
    {
        if (Rules is { Count: > 0 } custom)
        {
            return custom;
        }

        int minLen = Math.Max(1, MinLength);
        return (WkPasswordRule[])
            [
                new WkPasswordRule
                {
                    Label = WkUIStrings.Format(WkUIStrings.Current.RuleMinLengthFormat, minLen),
                    Predicate = pwd => pwd.Length >= minLen,
                },
                new WkPasswordRule
                {
                    Label = WkUIStrings.Current.RuleUppercase,
                    Predicate = ContainsUpper,
                },
                new WkPasswordRule
                {
                    Label = WkUIStrings.Current.RuleLowercase,
                    Predicate = ContainsLower,
                },
                new WkPasswordRule
                {
                    Label = WkUIStrings.Current.RuleDigit,
                    Predicate = ContainsDigit,
                },
                new WkPasswordRule
                {
                    Label = WkUIStrings.Current.RuleSymbol,
                    Predicate = ContainsSymbol,
                },
            ];
    }

    private void Evaluate()
    {
        string pwd = Password ?? string.Empty;
        IReadOnlyList<WkPasswordRule> rules = ResolveEffectiveRules();
        int passed = 0;

        _rulesStack.IsVisible = ShowRules;
        _rulesStack.Children.Clear();

        for (int i = 0; i < rules.Count; i++)
        {
            WkPasswordRule rule = rules[i];
            bool ok = pwd.Length > 0 && rule.Predicate(pwd);
            if (ok)
            {
                passed++;
            }

            if (ShowRules)
            {
                _rulesStack.Children.Add(
                    new HorizontalStackLayout
                    {
                        Spacing = Spacings.Space75,
                        VerticalOptions = LayoutOptions.Center,
                        Children =
                        {
                            new WkIcon
                            {
                                Glyph = ok
                                    ? MaterialGlyphs.CheckCircle
                                    : MaterialGlyphs.RadioButtonUnchecked,
                                Size = WkSize.Small,
                                Tone = ok ? WkTone.Success : WkTone.Muted,
                                IsEnabled = IsEnabled,
                            }.CenterVertical(),
                            new WkLabel
                            {
                                Text = rule.Label,
                                Variant = WkLabelVariant.BodySmall,
                                Tone = ok ? WkTone.Default : WkTone.Muted,
                                IsEnabled = IsEnabled,
                            }.CenterVertical(),
                        },
                    }
                );
            }
        }

        int nextScore =
            pwd.Length == 0 || rules.Count == 0
                ? 0
                : Math.Clamp(
                    (int)Math.Floor((double)passed / rules.Count * SegmentCount),
                    passed > 0 ? 1 : 0,
                    SegmentCount
                );

        (string colorKey, string labelText, WkTone labelTone) = nextScore switch
        {
            1 => (ColorKeys.Error, WkUIStrings.Current.PasswordWeak, WkTone.Error),
            2 => (ColorKeys.Warning, WkUIStrings.Current.PasswordFair, WkTone.Warning),
            3 => (ColorKeys.Info, WkUIStrings.Current.PasswordGood, WkTone.Info),
            4 => (ColorKeys.Success, WkUIStrings.Current.PasswordStrong, WkTone.Success),
            _ => (ColorKeys.SurfaceContainerHighest, string.Empty, WkTone.Muted),
        };

        for (int i = 0; i < SegmentCount; i++)
        {
            bool filled = IsEnabled && i < nextScore;
            WkToneResources.SetDynamicBackground(
                _segments[i],
                filled ? colorKey : ColorKeys.SurfaceContainerHighest
            );
        }

        _strengthLabel.Text = labelText;
        _strengthLabel.Tone = labelTone;
        _strengthLabel.IsVisible = pwd.Length > 0;
        _strengthLabel.IsEnabled = IsEnabled;

        if (nextScore != Score)
        {
            Score = nextScore;
            OnPropertyChanged(nameof(Score));
            ScoreChanged?.Invoke(this, Score);
        }
    }
}
