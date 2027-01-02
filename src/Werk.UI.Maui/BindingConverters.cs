using CommunityToolkit.Maui.Markup;
using Microsoft.Maui.Controls;

namespace Werk.UI.Maui;

/// <summary>
/// Shared <see cref="IValueConverter"/> instances for XAML and C# Markup data bindings.
/// </summary>
public static partial class BindingConverters
{
    /// <summary>
    /// Converts a <see cref="bool"/> value to its logical negation in both binding directions.
    /// </summary>
    public static readonly IValueConverter InvertedBool = new FuncConverter<bool, bool>(
        static value => !value,
        static value => !value
    );
}
