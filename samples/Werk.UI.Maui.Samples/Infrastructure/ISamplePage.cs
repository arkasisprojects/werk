using System.Collections.Generic;
using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Samples.Infrastructure;

public partial interface ISamplePage
{
    string PageId { get; }
    string Category { get; }
    string Title { get; }
    ScrollView? PrimaryScrollView { get; }
    Dictionary<string, VisualElement> Targets { get; }
    Dictionary<string, object?> Diagnostics { get; }

    View BuildContent();
}
