using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Column definition (width, cell rendering, alignment, and optional sorting) for <see cref="WkDataTable"/>.
/// </summary>
public sealed partial record class WkDataColumn(
    string Key,
    string Header,
    GridLength Width,
    Func<object, View>? CellFactory = null,
    Func<object, string?>? TextSelector = null,
    Func<object, IComparable?>? SortKeySelector = null,
    bool IsSortable = false,
    TextAlignment Alignment = TextAlignment.Start
);
