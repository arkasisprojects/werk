using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Horizontal multi-step progress tracker built from <see cref="WkStepItem"/> entries with optional step selection for wizard or workflow screens.
/// </summary>
public sealed partial class WkStepIndicator : ContentView
{
    private const double NodeDiameter = 28.0;

    private readonly Grid _grid;
    private readonly List<StepNode> _nodes = [];
    private readonly WkCollectionSubscription _itemsSubscription;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkStepIndicator"/> class.
    /// </summary>
    public WkStepIndicator()
    {
        Content = new Grid { ColumnSpacing = 0.0 }.Assign(out _grid);
        _itemsSubscription = new(this, SyncSteps);
    }

    /// <summary>
    /// Occurs with the zero-based step index when the user selects a non-active step while <see cref="AllowStepSelection"/> is <see langword="true"/> and the control is enabled.
    /// </summary>
    public event EventHandler<int>? StepSelected;

    /// <summary>
    /// Gets or sets the ordered collection of step descriptors rendered horizontally.
    /// </summary>
    /// <remarks>
    /// Synchronizes step nodes when replaced or when the underlying collection raises change notifications.
    /// </remarks>
    [BindableProperty]
    public partial IReadOnlyList<WkStepItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets the zero-based index of the active step.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default and is clamped to <c>[0, Items.Count]</c>. Steps below this index render as completed; setting it to <c>Items.Count</c> marks all steps completed.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial int CurrentStep { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether tapping a non-active step updates <see cref="CurrentStep"/> and raises <see cref="StepSelected"/>.
    /// </summary>
    [BindableProperty]
    public partial bool AllowStepSelection { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Items):
                _itemsSubscription.Set(Items);
                SyncSteps();
                break;
            case nameof(CurrentStep):
            case nameof(AllowStepSelection):
            case nameof(IsEnabled):
                SyncSteps();
                break;
        }
    }

    private void SyncSteps()
    {
        if (Items is not { Count: > 0 } items)
        {
            _grid.Children.Clear();
            _grid.ColumnDefinitions.Clear();
            _nodes.Clear();
            return;
        }

        if (_nodes.Count != items.Count)
        {
            BuildStepNodes(items.Count);
        }

        int activeStep = Math.Clamp(CurrentStep, 0, items.Count);
        for (int index = 0; index < items.Count; index++)
        {
            if (items[index] is { } stepItem)
            {
                UpdateStepNode(_nodes[index], stepItem, index, items.Count, activeStep);
            }
        }
    }

    private void BuildStepNodes(int count)
    {
        _grid.Children.Clear();
        _grid.ColumnDefinitions.Clear();
        _nodes.Clear();

        ColumnDefinition[] columns = new ColumnDefinition[count];
        for (int index = 0; index < count; index++)
        {
            int capturedIndex = index;
            columns[index] = new ColumnDefinition(GridLength.Star);

            BoxView leftConnector = new BoxView { HeightRequest = ControlSizes.StrokeThick }
                .FillHorizontal()
                .CenterVertical();
            BoxView rightConnector = new BoxView { HeightRequest = ControlSizes.StrokeThick }
                .FillHorizontal()
                .CenterVertical();
            WkAccessibility.SetDecorative(leftConnector);
            WkAccessibility.SetDecorative(rightConnector);

            WkIconSource iconSource = new()
            {
                IconSize = WkSize.Small,
                Size = ControlSizes.IconExtraSmall,
            };
            Image iconImage = new Image { Source = iconSource, Aspect = Aspect.AspectFit }
                .Size(ControlSizes.IconExtraSmall)
                .Center();
            WkAccessibility.SetDecorative(iconImage);

            WkLabel numberLabel = new WkLabel
            {
                Variant = WkLabelVariant.LabelLarge,
                FontAutoScalingEnabled = false,
            }.Center();
            WkAccessibility.SetDecorative(numberLabel);

            Border circle = new Border
            {
                InputTransparent = true,
                StrokeThickness = ControlSizes.StrokeMedium,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Full),
                },
            }
                .Fill()
                .Padding(0);

            Grid circleHost = new Grid { Children = { circle, iconImage, numberLabel } }
                .Size(NodeDiameter)
                .Center();

            WkLabel titleLabel = new WkLabel
            {
                MaxLines = 2,
                LineBreakMode = LineBreakMode.TailTruncation,
                HorizontalTextAlignment = TextAlignment.Center,
            }
                .Margin(Spacings.Space50, 0.0)
                .CenterHorizontal();
            WkAccessibility.SetDecorative(titleLabel);

            WkLabel subtitleLabel = new WkLabel
            {
                Variant = WkLabelVariant.LabelSmall,
                Tone = WkTone.Muted,
                MaxLines = 1,
                LineBreakMode = LineBreakMode.TailTruncation,
                HorizontalTextAlignment = TextAlignment.Center,
            }
                .Margin(Spacings.Space50, 0.0)
                .CenterHorizontal();
            WkAccessibility.SetDecorative(subtitleLabel);

            BoxView stateLayer = new BoxView { InputTransparent = true, Opacity = 0.0 }.Fill();
            WkAccessibility.SetDecorative(stateLayer);

            VerticalStackLayout stack = new VerticalStackLayout
            {
                Spacing = Spacings.Space75,
                Children =
                {
                    new Grid
                    {
                        ColumnSpacing = 0.0,
                        ColumnDefinitions = GridRowsColumns.Columns.Define(
                            GridLength.Star,
                            GridLength.Auto,
                            GridLength.Star
                        ),
                        Children =
                        {
                            leftConnector.Column(0),
                            circleHost.Column(1),
                            rightConnector.Column(2),
                        },
                    }.Height(NodeDiameter),
                    titleLabel,
                    subtitleLabel,
                },
            }
                .Padding(0.0, Spacings.Space50)
                .FillHorizontal();

            SfEffectsView effects = WkToneResources.CreateEffectsView(
                new Grid { Children = { stateLayer, stack } }
            );
            Border hitBorder = new Border
            {
                StrokeThickness = ControlSizes.StrokeNone,
                Stroke = Brush.Transparent,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
                Content = effects,
            }.Padding(0);

            StepNode node = new(
                leftConnector,
                rightConnector,
                circle,
                iconImage,
                iconSource,
                numberLabel,
                titleLabel,
                subtitleLabel,
                stateLayer,
                effects,
                hitBorder,
                UpdateNodeStateLayer
            );

            effects.TouchUp += (_, _) =>
            {
                int activeStep = Items is { Count: > 0 } current
                    ? Math.Clamp(CurrentStep, 0, current.Count)
                    : -1;
                if (!AllowStepSelection || !IsEnabled || capturedIndex == activeStep)
                {
                    return;
                }

                CurrentStep = capturedIndex;
                StepSelected?.Invoke(this, capturedIndex);
            };

            _nodes.Add(node);
            _grid.Children.Add(hitBorder.Column(index));
        }

        _grid.ColumnDefinitions = [.. columns];
    }

    private void UpdateStepNode(
        StepNode node,
        WkStepItem item,
        int index,
        int count,
        int activeStep
    )
    {
        bool isCompleted = index < activeStep;
        bool isActive = index == activeStep;
        bool isInteractive = AllowStepSelection && IsEnabled && !isActive;
        node.IsInteractive = isInteractive;

        node.LeftConnector.IsVisible = index > 0;
        node.RightConnector.IsVisible = index < count - 1;
        node.LeftConnector.SetDynamicResource(
            BoxView.ColorProperty,
            !IsEnabled ? ColorKeys.OutlineDisabled
                : index <= activeStep ? ColorKeys.Primary
                : ColorKeys.OutlineVariant
        );
        node.RightConnector.SetDynamicResource(
            BoxView.ColorProperty,
            !IsEnabled ? ColorKeys.OutlineDisabled
                : isCompleted ? ColorKeys.Primary
                : ColorKeys.OutlineVariant
        );

        string contentColorKey;
        if (!IsEnabled)
        {
            WkToneResources.SetDynamicBackground(
                node.Circle,
                isCompleted ? ColorKeys.OnSurfaceDisabledContainer
                    : isActive ? ColorKeys.SurfaceContainer
                    : ColorKeys.OnSurfaceDisabledSubtle
            );
            WkToneResources.SetDynamicStroke(
                node.Circle,
                isCompleted ? ColorKeys.OnSurfaceDisabledContainer
                    : isActive ? ColorKeys.OnSurfaceDisabled
                    : ColorKeys.OutlineDisabled,
                ControlSizes.StrokeMedium
            );
            contentColorKey = ColorKeys.OnSurfaceDisabled;
        }
        else if (isCompleted)
        {
            WkToneResources.SetDynamicBackground(node.Circle, ColorKeys.Primary);
            WkToneResources.SetDynamicStroke(
                node.Circle,
                ColorKeys.Primary,
                ControlSizes.StrokeMedium
            );
            contentColorKey = ColorKeys.OnPrimary;
        }
        else if (isActive)
        {
            WkToneResources.SetDynamicBackground(node.Circle, ColorKeys.PrimaryContainer);
            WkToneResources.SetDynamicStroke(
                node.Circle,
                ColorKeys.Primary,
                ControlSizes.StrokeMedium
            );
            contentColorKey = ColorKeys.OnPrimaryContainer;
        }
        else
        {
            WkToneResources.SetDynamicBackground(node.Circle, ColorKeys.Surface);
            WkToneResources.SetDynamicStroke(
                node.Circle,
                ColorKeys.OutlineVariant,
                ControlSizes.StrokeMedium
            );
            contentColorKey = ColorKeys.OnSurfaceVariant;
        }

        if (isCompleted || !string.IsNullOrEmpty(item.Glyph))
        {
            node.IconSource.Glyph = isCompleted ? MaterialGlyphs.Check : item.Glyph ?? string.Empty;
            node.IconSource.ColorKey = contentColorKey;
            node.IconImage.IsVisible = true;
            node.NumberLabel.IsVisible = false;
        }
        else
        {
            node.NumberLabel.Text = (index + 1).ToString(CultureInfo.InvariantCulture);
            node.NumberLabel.CustomColorKey = contentColorKey;
            node.NumberLabel.IsVisible = true;
            node.IconImage.IsVisible = false;
        }

        node.TitleLabel.Text = item.Title;
        node.TitleLabel.Variant = isActive ? WkLabelVariant.LabelLarge : WkLabelVariant.BodySmall;
        node.TitleLabel.Tone =
            isActive ? WkTone.Primary
            : isCompleted ? WkTone.Default
            : WkTone.Muted;
        node.TitleLabel.IsEnabled = IsEnabled;

        bool hasSubtitle = !string.IsNullOrWhiteSpace(item.Subtitle);
        node.SubtitleLabel.Text = item.Subtitle ?? string.Empty;
        node.SubtitleLabel.IsVisible = hasSubtitle;
        node.SubtitleLabel.IsEnabled = IsEnabled;

        if (!isInteractive)
        {
            node.Pointer.Reset();
        }

        WkToneResources.SetInteractive(node.Effects, isInteractive);
        node.StateLayer.SetDynamicResource(BoxView.ColorProperty, ColorKeys.OnSurface);
        UpdateNodeStateLayer(node);

        WkUIStrings strings = WkUIStrings.Current;
        string status =
            isCompleted ? strings.StepCompleted
            : isActive ? strings.StepCurrent
            : strings.StepUpcoming;
        string semantics = WkAccessibility.JoinParts(
            WkUIStrings.Format(strings.StepOfFormat, index + 1, count),
            item.Title,
            item.Subtitle,
            status
        ) ?? string.Empty;
        WkAccessibility.SetSemantics(node.Effects, semantics);
    }

    private void UpdateNodeStateLayer(StepNode node)
    {
        node.StateLayer.Opacity = node.Pointer.ResolveOpacity(node.IsInteractive);
    }
}
