using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Styles;

/// <summary>
/// Aggregated <see cref="ResourceDictionary"/> containing implicit Werk.UI.Maui styles for pages, shells, and hybrid web views.
/// </summary>
public sealed partial class WkDesignSystemStyles : ResourceDictionary
{
    /// <summary>
    /// Initializes a new instance of <see cref="WkDesignSystemStyles"/> populated with <see cref="WkPageStyles.ContentPage"/>, <see cref="WkPageStyles.Shell"/>, and <see cref="WkPageStyles.HybridWebView"/>.
    /// </summary>
    public WkDesignSystemStyles()
    {
        Add(WkPageStyles.ContentPage);
        Add(WkPageStyles.Shell);
        Add(WkPageStyles.HybridWebView);
    }
}
