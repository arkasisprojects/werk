using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Feedback;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkProgressPage : ISamplePage
{
    public string PageId => "feedback/wkprogress";
    public string Category => "Feedback";
    public string Title => "WkProgress / Spinner";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        WkProgressSpinner spinnerPrimary = new() { WidthRequest = 36, HeightRequest = 36 };
        spinnerPrimary.SetColorKey(ColorKeys.Primary);
        spinnerPrimary.SetSpinning(true);
        Targets["spinner-primary"] = spinnerPrimary;

        WkProgressSpinner spinnerError = new() { WidthRequest = 36, HeightRequest = 36 };
        spinnerError.SetColorKey(ColorKeys.Error);
        spinnerError.SetSpinning(true);
        Targets["spinner-error"] = spinnerError;

        bool isSpinning = true;
        WkButton toggleSpinner = new()
        {
            Text = "Stop Spinners",
            Variant = WkButtonVariant.Outlined,
        };
        toggleSpinner.Clicked += (_, _) =>
        {
            isSpinning = !isSpinning;
            spinnerPrimary.SetSpinning(isSpinning);
            spinnerError.SetSpinning(isSpinning);
            toggleSpinner.Text = isSpinning ? "Stop Spinners" : "Start Spinners";
            Diagnostics["isSpinning"] = isSpinning;
        };
        Targets["toggle-spinners"] = toggleSpinner;
        Diagnostics["isSpinning"] = true;

        WkProgressIndicator circularIndeterminate = new()
        {
            Variant = WkProgressIndicatorVariant.Circular,
            IsIndeterminate = true,
            Size = WkSize.Large,
            Tone = WkTone.Primary,
        };
        Targets["indicator-circular-indeterminate"] = circularIndeterminate;

        WkProgressIndicator linearIndeterminate = new()
        {
            Variant = WkProgressIndicatorVariant.Linear,
            IsIndeterminate = true,
            Size = WkSize.Large,
            Tone = WkTone.Primary,
            WidthRequest = 320,
        };
        Targets["indicator-linear-indeterminate"] = linearIndeterminate;

        VerticalStackLayout body = new()
        {
            Spacing = Spacings.Space250,
            Padding = new Thickness(Spacings.Space300),
            Children =
            {
                new WkLabel
                {
                    Text = "WkProgressSpinner (Standalone)",
                    Variant = WkLabelVariant.TitleSmall,
                },
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space300,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { spinnerPrimary, spinnerError, toggleSpinner },
                },
                new WkDivider(),
                new WkLabel
                {
                    Text = "WkProgressIndicator (Circular Indeterminate)",
                    Variant = WkLabelVariant.TitleSmall,
                },
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space300,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Circular,
                            IsIndeterminate = true,
                            Size = WkSize.Small,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Circular,
                            IsIndeterminate = true,
                            Size = WkSize.Medium,
                        },
                        circularIndeterminate,
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Circular,
                            IsIndeterminate = true,
                            Tone = WkTone.Error,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Circular,
                            IsIndeterminate = true,
                            IsEnabled = false,
                        },
                    },
                },
                new WkDivider(),
                new WkLabel
                {
                    Text = "WkProgressIndicator (Circular Determinate)",
                    Variant = WkLabelVariant.TitleSmall,
                },
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space300,
                    Children =
                    {
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Circular,
                            IsIndeterminate = false,
                            Progress = 0,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Circular,
                            IsIndeterminate = false,
                            Progress = 35,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Circular,
                            IsIndeterminate = false,
                            Progress = 75,
                            Tone = WkTone.Success,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Circular,
                            IsIndeterminate = false,
                            Progress = 100,
                            Tone = WkTone.Info,
                        },
                    },
                },
                new WkDivider(),
                new WkLabel
                {
                    Text = "WkProgressIndicator (Linear Indeterminate & Determinate)",
                    Variant = WkLabelVariant.TitleSmall,
                },
                new VerticalStackLayout
                {
                    Spacing = Spacings.Space150,
                    WidthRequest = 360,
                    HorizontalOptions = LayoutOptions.Start,
                    Children =
                    {
                        linearIndeterminate,
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Linear,
                            IsIndeterminate = true,
                            Size = WkSize.Small,
                            Tone = WkTone.Warning,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Linear,
                            IsIndeterminate = false,
                            Progress = 35,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Linear,
                            IsIndeterminate = false,
                            Progress = 75,
                            Tone = WkTone.Success,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Linear,
                            IsIndeterminate = false,
                            Progress = 100,
                            Tone = WkTone.Error,
                        },
                        new WkProgressIndicator
                        {
                            Variant = WkProgressIndicatorVariant.Linear,
                            IsIndeterminate = false,
                            Progress = 60,
                            IsEnabled = false,
                        },
                    },
                },
            },
        };

        ScrollView scroll = new() { Content = body };
        PrimaryScrollView = scroll;
        return scroll;
    }
}
