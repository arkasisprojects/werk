using CommunityToolkit.Maui;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Typography;

/// <summary>
/// Themed text <see cref="Label"/> styled by <see cref="WkLabelVariant"/>, <see cref="WkTone"/>, or an explicit <see cref="CustomColorKey"/>, with disabled dimming.
/// </summary>
public sealed partial class WkLabel : Label
{
    private bool _hasExplicitHeadingLevel;
    private bool _applyingHeadingLevel;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkLabel"/> class with font auto-scaling enabled and default variant and tone applied.
    /// </summary>
    public WkLabel()
    {
        FontAutoScalingEnabled = true;
        ApplyVariant(Variant);
        ApplyTone();
    }

    /// <summary>
    /// Gets or sets the typography scale token applied to the label.
    /// </summary>
    /// <remarks>
    /// Automatically assigns <see cref="SemanticProperties.HeadingLevelProperty"/> (<see cref="SemanticHeadingLevel.Level1"/> for display variants, <see cref="SemanticHeadingLevel.Level2"/> for large and medium headlines, <see cref="SemanticHeadingLevel.Level3"/> for small headlines, and <see cref="SemanticHeadingLevel.None"/> otherwise) until the heading level is set explicitly.
    /// </remarks>
    [BindableProperty]
    public partial WkLabelVariant Variant { get; set; } = WkLabelVariant.BodyMedium;

    /// <summary>
    /// Gets or sets the semantic tone resolving the text color resource key when <see cref="CustomColorKey"/> is not set.
    /// </summary>
    [BindableProperty]
    public partial WkTone Tone { get; set; } = WkTone.Default;

    /// <summary>
    /// Gets or sets an optional dynamic color resource key overriding <see cref="Tone"/> while enabled.
    /// </summary>
    /// <remarks>
    /// Ignored while disabled, when <see cref="ColorKeys.OnSurfaceDisabled"/> is applied.
    /// </remarks>
    [BindableProperty]
    public partial string? CustomColorKey { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (
            !_applyingHeadingLevel
            && propertyName == SemanticProperties.HeadingLevelProperty.PropertyName
        )
        {
            _hasExplicitHeadingLevel = true;
            return;
        }

        switch (propertyName)
        {
            case nameof(Variant):
                ApplyVariant(Variant);
                break;
            case nameof(Tone):
            case nameof(CustomColorKey):
            case nameof(IsEnabled):
                ApplyTone();
                break;
        }
    }

    private void ApplyVariant(WkLabelVariant variant)
    {
        Theme.Typography typography = variant switch
        {
            WkLabelVariant.DisplayLarge => Theme.Typography.DisplayLarge,
            WkLabelVariant.DisplayMedium => Theme.Typography.DisplayMedium,
            WkLabelVariant.DisplaySmall => Theme.Typography.DisplaySmall,
            WkLabelVariant.HeadlineLarge => Theme.Typography.HeadlineLarge,
            WkLabelVariant.HeadlineMedium => Theme.Typography.HeadlineMedium,
            WkLabelVariant.HeadlineSmall => Theme.Typography.HeadlineSmall,
            WkLabelVariant.TitleLarge => Theme.Typography.TitleLarge,
            WkLabelVariant.TitleMedium => Theme.Typography.TitleMedium,
            WkLabelVariant.TitleSmall => Theme.Typography.TitleSmall,
            WkLabelVariant.BodyLarge => Theme.Typography.BodyLarge,
            WkLabelVariant.BodySmall => Theme.Typography.BodySmall,
            WkLabelVariant.LabelLarge => Theme.Typography.LabelLarge,
            WkLabelVariant.LabelMedium => Theme.Typography.LabelMedium,
            WkLabelVariant.LabelSmall => Theme.Typography.LabelSmall,
            WkLabelVariant.Code => Theme.Typography.CodeMedium,
            _ => Theme.Typography.BodyMedium,
        };

        typography.ApplyTo(this);

        if (!_hasExplicitHeadingLevel)
        {
            _applyingHeadingLevel = true;
            try
            {
                SemanticProperties.SetHeadingLevel(
                    this,
                    variant switch
                    {
                        WkLabelVariant.DisplayLarge
                        or WkLabelVariant.DisplayMedium
                        or WkLabelVariant.DisplaySmall => SemanticHeadingLevel.Level1,
                        WkLabelVariant.HeadlineLarge or WkLabelVariant.HeadlineMedium =>
                            SemanticHeadingLevel.Level2,
                        WkLabelVariant.HeadlineSmall => SemanticHeadingLevel.Level3,
                        _ => SemanticHeadingLevel.None,
                    }
                );
            }
            finally
            {
                _applyingHeadingLevel = false;
            }
        }
    }

    private void ApplyTone()
    {
        string colorKey =
            !IsEnabled ? ColorKeys.OnSurfaceDisabled
            : !string.IsNullOrEmpty(CustomColorKey) ? CustomColorKey
            : WkToneResources.Resolve(Tone).ForegroundKey;

        SetDynamicResource(TextColorProperty, colorKey);
    }
}
