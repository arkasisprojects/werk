using System;
using System.Collections.Generic;
using Microsoft.Maui.Accessibility;
using Microsoft.Maui.Controls;

namespace Werk.UI.Maui.Widgets.Primitives;

/// <summary>
/// Helpers for configuring MAUI semantic accessibility properties, decorative exclusions, and screen-reader announcements.
/// </summary>
public static partial class WkAccessibility
{
    /// <summary>
    /// Determines whether <paramref name="propertyName"/> matches a tracked <see cref="SemanticProperties"/> property.
    /// </summary>
    /// <param name="propertyName">The name of the bindable property that changed.</param>
    /// <returns><see langword="true"/> when <paramref name="propertyName"/> equals <see cref="SemanticProperties.DescriptionProperty"/> or <see cref="SemanticProperties.HintProperty"/> property names; otherwise, <see langword="false"/>.</returns>
    public static bool IsSemanticProperty(string? propertyName)
    {
        return propertyName == SemanticProperties.DescriptionProperty.PropertyName
            || propertyName == SemanticProperties.HintProperty.PropertyName;
    }

    /// <summary>
    /// Applies trimmed semantic description and hint values to <paramref name="element"/>, clearing each property when null or whitespace.
    /// </summary>
    /// <param name="element">The visual element whose semantic properties are updated.</param>
    /// <param name="description">Optional accessible description text; cleared when <see langword="null"/> or whitespace.</param>
    /// <param name="hint">Optional accessible hint text; cleared when <see langword="null"/> or whitespace.</param>
    public static void SetSemantics(
        VisualElement element,
        string? description = null,
        string? hint = null
    )
    {
        if (!string.IsNullOrWhiteSpace(description))
        {
            SemanticProperties.SetDescription(element, description.Trim());
        }
        else
        {
            element.ClearValue(SemanticProperties.DescriptionProperty);
        }

        if (!string.IsNullOrWhiteSpace(hint))
        {
            SemanticProperties.SetHint(element, hint.Trim());
        }
        else
        {
            element.ClearValue(SemanticProperties.HintProperty);
        }
    }

    /// <summary>
    /// Copies semantic description and hint from <paramref name="source"/> to <paramref name="target"/>, using fallback values when source values are absent or whitespace.
    /// </summary>
    /// <param name="source">The element from which semantic properties are read.</param>
    /// <param name="target">The element that receives the resolved semantic properties.</param>
    /// <param name="fallbackDescription">Fallback description used when <paramref name="source"/> has no non-whitespace description.</param>
    /// <param name="fallbackHint">Fallback hint used when <paramref name="source"/> has no non-whitespace hint.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="target"/> is the same instance as <paramref name="source"/>.</exception>
    public static void ForwardSemantics(
        VisualElement source,
        VisualElement target,
        string? fallbackDescription = null,
        string? fallbackHint = null
    )
    {
        if (ReferenceEquals(source, target))
        {
            throw new ArgumentException(
                "Target element must differ from source element.",
                nameof(target)
            );
        }

        string? sourceDescription = SemanticProperties.GetDescription(source);
        string? effectiveDescription = !string.IsNullOrWhiteSpace(sourceDescription)
            ? sourceDescription
            : fallbackDescription;

        string? sourceHint = SemanticProperties.GetHint(source);
        string? effectiveHint = !string.IsNullOrWhiteSpace(sourceHint) ? sourceHint : fallbackHint;

        SetSemantics(target, effectiveDescription, effectiveHint);
    }

    /// <summary>
    /// Marks <paramref name="element"/> and its subtree as decorative so assistive technologies ignore them.
    /// </summary>
    /// <param name="element">The visual element to exclude from the accessibility tree.</param>
    public static void SetDecorative(VisualElement element)
    {
        AutomationProperties.SetIsInAccessibleTree(element, false);
        AutomationProperties.SetExcludedWithChildren(element, true);
    }

    /// <summary>
    /// Clears decorative exclusion values on <paramref name="element"/>, restoring default accessibility tree participation.
    /// </summary>
    /// <param name="element">The visual element whose <see cref="AutomationProperties"/> exclusions are cleared.</param>
    public static void ClearDecorative(VisualElement element)
    {
        element.ClearValue(AutomationProperties.IsInAccessibleTreeProperty);
        element.ClearValue(AutomationProperties.ExcludedWithChildrenProperty);
    }

    /// <summary>
    /// Joins non-empty, trimmed text fragments with <c>", "</c> for composite accessible descriptions.
    /// </summary>
    /// <param name="parts">Candidate text parts; <see langword="null"/> and whitespace-only entries are ignored.</param>
    /// <returns>The comma-separated combined string, or <see langword="null"/> when no non-empty parts are supplied.</returns>
    public static string? JoinParts(params string?[] parts)
    {
        List<string>? nonEmpty = null;
        for (int i = 0; i < parts.Length; i++)
        {
            string? part = parts[i];
            if (string.IsNullOrWhiteSpace(part))
            {
                continue;
            }

            nonEmpty ??= [];
            nonEmpty.Add(part.Trim());
        }

        return nonEmpty is { Count: > 0 } ? string.Join(", ", nonEmpty) : null;
    }

    /// <summary>
    /// Announces <paramref name="message"/> through <see cref="SemanticScreenReader.Default"/> when non-empty.
    /// </summary>
    /// <param name="message">The text to announce; <see langword="null"/> or whitespace-only values are ignored.</param>
    /// <remarks>Non-critical exceptions raised by the platform screen reader are suppressed.</remarks>
    public static void Announce(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        try
        {
            SemanticScreenReader.Default.Announce(message.Trim());
        }
        catch (Exception ex) when (WkToneResources.IsNonCriticalException(ex)) { }
    }
}
