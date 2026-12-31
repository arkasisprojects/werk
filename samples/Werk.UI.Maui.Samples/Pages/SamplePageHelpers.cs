using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public static partial class SamplePageHelpers
{
    public static (ScrollView Scroll, VerticalStackLayout Body) CreateScrollPage(
        double spacing = Spacings.Space200
    )
    {
        VerticalStackLayout body = new()
        {
            Spacing = spacing,
            Padding = new Thickness(Spacings.Space300),
        };
        ScrollView scroll = new() { Content = body };
        return (scroll, body);
    }

    public static void AddSection(VerticalStackLayout body, string title, params View[] views)
    {
        if (body.Children.Count > 0)
        {
            body.Children.Add(new WkDivider());
        }

        body.Children.Add(
            new WkLabel
            {
                Text = title.ToUpperInvariant(),
                Variant = WkLabelVariant.LabelSmall,
                Tone = WkTone.Muted,
            }
        );
        foreach (View view in views)
        {
            body.Children.Add(view);
        }
    }

    public static HorizontalStackLayout Row(params View[] views)
    {
        HorizontalStackLayout row = new()
        {
            Spacing = Spacings.Space150,
            VerticalOptions = LayoutOptions.Center,
        };
        foreach (View view in views)
        {
            row.Children.Add(view);
        }

        return row;
    }

    public static FlexLayout WrapRow(params View[] views)
    {
        FlexLayout flex = new()
        {
            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
            AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center,
        };
        foreach (View view in views)
        {
            view.Margin = new Thickness(0.0, 0.0, Spacings.Space150, Spacings.Space100);
            flex.Children.Add(view);
        }

        return flex;
    }
}
