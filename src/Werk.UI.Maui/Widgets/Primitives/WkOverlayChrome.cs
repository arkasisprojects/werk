using System;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Typography;
using MauiLayout = Microsoft.Maui.Controls.Layout;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Shared header and parent-detachment helpers for overlay surfaces such as popups, dialogs, and sheets.
/// </summary>
public static partial class WkOverlayChrome
{
    /// <summary>
    /// Creates a horizontal overlay header containing an optional title, optional extra action view, and a close button.
    /// </summary>
    /// <param name="title">Header title text; the title label is hidden when <see langword="null"/> or whitespace.</param>
    /// <param name="onClose">Callback invoked when the close button is clicked.</param>
    /// <param name="titleLabel">Receives the created <see cref="WkLabel"/> displaying <paramref name="title"/>.</param>
    /// <param name="extraAction">Optional trailing action view placed immediately before the close button.</param>
    /// <param name="titleVariant">Typography variant applied to <paramref name="titleLabel"/>.</param>
    /// <returns>A configured <see cref="Grid"/> header layout.</returns>
    public static Grid CreateHeader(
        string? title,
        Action onClose,
        out WkLabel titleLabel,
        View? extraAction = null,
        WkLabelVariant titleVariant = WkLabelVariant.TitleMedium
    )
    {
        Grid header = new()
        {
            ColumnSpacing = Spacings.Space100,
            ColumnDefinitions = extraAction is null
                ? GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto)
                : GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto, GridLength.Auto),
        };

        titleLabel = new WkLabel
        {
            Text = title ?? string.Empty,
            Variant = titleVariant,
            MaxLines = 2,
            LineBreakMode = LineBreakMode.TailTruncation,
            IsVisible = !string.IsNullOrWhiteSpace(title),
        }
            .CenterVertical()
            .Column(0);
        header.Children.Add(titleLabel);

        WkIconButton closeButton = new() { Glyph = MaterialGlyphs.Close, Size = WkSize.Small };
        WkAccessibility.SetSemantics(closeButton, WkUIStrings.Current.Close);
        closeButton.Clicked += (_, _) => onClose();

        if (extraAction is not null)
        {
            header.Children.Add(extraAction.CenterVertical().Column(1));
            header.Children.Add(closeButton.CenterVertical().Column(2));
        }
        else
        {
            header.Children.Add(closeButton.CenterVertical().Column(1));
        }

        return header;
    }

    /// <summary>
    /// Removes <paramref name="view"/> from its immediate MAUI or Syncfusion container parent, if recognized.
    /// </summary>
    /// <param name="view">The view to detach from <see cref="Element.Parent"/>.</param>
    /// <remarks>Handles <see cref="ContentView"/>, <see cref="Border"/>, <see cref="ScrollView"/>, <see cref="ContentPage"/>, <see cref="SfContentView"/>, and <see cref="Microsoft.Maui.Controls.Layout"/> parents.</remarks>
    public static void DetachFromParent(View view)
    {
        switch (view.Parent)
        {
            case ContentView contentView when ReferenceEquals(contentView.Content, view):
                contentView.Content = null;
                break;
            case Border border when ReferenceEquals(border.Content, view):
                border.Content = null;
                break;
            case ScrollView scrollView when ReferenceEquals(scrollView.Content, view):
                scrollView.Content = null;
                break;
            case ContentPage contentPage when ReferenceEquals(contentPage.Content, view):
                contentPage.Content = null;
                break;
            case SfContentView sfContentView when ReferenceEquals(sfContentView.Content, view):
                sfContentView.ClearValue(SfContentView.ContentProperty);
                break;
            case MauiLayout layout:
                _ = layout.Children.Remove(view);
                break;
        }
    }
}
