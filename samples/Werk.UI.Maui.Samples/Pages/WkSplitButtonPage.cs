using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Samples.Infrastructure;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Overlays;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Samples.Pages;

public sealed partial class WkSplitButtonPage : ISamplePage
{
    public string PageId => "buttons/wksplitbutton";
    public string Category => "Buttons";
    public string Title => "WkSplitButton";
    public ScrollView? PrimaryScrollView { get; private set; }
    public Dictionary<string, VisualElement> Targets { get; } = [];
    public Dictionary<string, object?> Diagnostics { get; } = [];

    public View BuildContent()
    {
        Targets.Clear();
        Diagnostics.Clear();

        int primaryClicks = 0;
        int menuItemClicks = 0;
        int menuClosedCount = 0;
        WkLabel logLabel = new()
        {
            Text = "Primary: 0 | MenuItem: 0 | Closed: 0 | Last: -",
            Variant = WkLabelVariant.BodySmall,
            Tone = WkTone.Muted,
        };

        void UpdateLog(string last)
        {
            Diagnostics["primaryClicks"] = primaryClicks;
            Diagnostics["menuItemClicks"] = menuItemClicks;
            Diagnostics["menuClosedCount"] = menuClosedCount;
            Diagnostics["lastEvent"] = last;
            logLabel.Text =
                $"Primary: {primaryClicks} | MenuItem: {menuItemClicks} | Closed: {menuClosedCount} | Last: {last}";
        }

        UpdateLog("-");

        WkActionItem[] CreateItems(string ownerId)
        {
            return
            [
                new()
                {
                    Label = "Save as draft",
                    Glyph = MaterialGlyphs.Edit,
                    Command = new Command(() =>
                    {
                        menuItemClicks++;
                        UpdateLog($"{ownerId}:draft");
                    }),
                },
                new()
                {
                    Label = "Download PDF",
                    Glyph = MaterialGlyphs.Download,
                    Command = new Command(() =>
                    {
                        menuItemClicks++;
                        UpdateLog($"{ownerId}:pdf");
                    }),
                },
                new()
                {
                    Label = "Delete",
                    Glyph = MaterialGlyphs.Delete,
                    Tone = WkTone.Error,
                    Command = new Command(() =>
                    {
                        menuItemClicks++;
                        UpdateLog($"{ownerId}:delete");
                    }),
                },
            ];
        }

        VerticalStackLayout body = new()
        {
            Spacing = Spacings.Space200,
            Padding = new Thickness(Spacings.Space300),
            Children = { logLabel, new WkDivider() },
        };

        foreach (WkButtonVariant variant in Enum.GetValues<WkButtonVariant>())
        {
            string id = $"split-{variant.ToString().ToLowerInvariant()}";
            WkSplitButton split = new()
            {
                Text = $"Action ({variant})",
                Glyph = MaterialGlyphs.Upload,
                Variant = variant,
                MenuTitle = $"{variant} Options",
                MenuItems = CreateItems(id),
            };
            split.Clicked += (_, _) =>
            {
                primaryClicks++;
                UpdateLog($"{id}:primary");
            };
            split.MenuClosed += (_, _) =>
            {
                menuClosedCount++;
                Diagnostics[$"isMenuOpen.{id}"] = split.IsMenuOpen;
                UpdateLog($"{id}:closed");
            };
            split.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(WkSplitButton.IsMenuOpen))
                {
                    Diagnostics[$"isMenuOpen.{id}"] = split.IsMenuOpen;
                }
            };
            Diagnostics[$"isMenuOpen.{id}"] = false;
            Targets[id] = split;

            body.Children.Add(
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space150,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { split },
                }
            );
        }

        WkSplitButton loading = new()
        {
            Text = "Loading",
            Variant = WkButtonVariant.Primary,
            IsLoading = true,
            MenuItems = CreateItems("split-loading"),
        };
        WkSplitButton disabled = new()
        {
            Text = "Disabled",
            Variant = WkButtonVariant.Primary,
            IsEnabled = false,
            MenuItems = CreateItems("split-disabled"),
        };
        Targets["split-loading"] = loading;
        Targets["split-disabled"] = disabled;

        body.Children.Add(new WkDivider());
        body.Children.Add(
            new HorizontalStackLayout
            {
                Spacing = Spacings.Space150,
                Children = { loading, disabled },
            }
        );

        ScrollView scroll = new() { Content = body };
        PrimaryScrollView = scroll;
        return scroll;
    }
}
