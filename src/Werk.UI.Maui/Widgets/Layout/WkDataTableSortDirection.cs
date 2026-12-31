namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Sort order applied to a column in <see cref="WkDataTable"/>.
/// </summary>
public enum WkDataTableSortDirection
{
    /// <summary>
    /// No column sorting is applied.
    /// </summary>
    None = 0,

    /// <summary>
    /// Rows are ordered from lowest to highest key value.
    /// </summary>
    Ascending,

    /// <summary>
    /// Rows are ordered from highest to lowest key value.
    /// </summary>
    Descending,
}
