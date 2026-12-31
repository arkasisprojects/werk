using System;
using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Feedback;

public sealed partial class WkStepIndicator
{
    private sealed partial class StepNode
    {
        public StepNode(
            BoxView leftConnector,
            BoxView rightConnector,
            Border circle,
            Image iconImage,
            WkIconSource iconSource,
            WkLabel numberLabel,
            WkLabel titleLabel,
            WkLabel subtitleLabel,
            BoxView stateLayer,
            SfEffectsView effects,
            Border hitBorder,
            Action<StepNode> onPointerChanged
        )
        {
            LeftConnector = leftConnector;
            RightConnector = rightConnector;
            Circle = circle;
            IconImage = iconImage;
            IconSource = iconSource;
            NumberLabel = numberLabel;
            TitleLabel = titleLabel;
            SubtitleLabel = subtitleLabel;
            StateLayer = stateLayer;
            Effects = effects;
            Pointer = new(hitBorder, () => onPointerChanged(this));
        }

        public BoxView LeftConnector { get; }
        public BoxView RightConnector { get; }
        public Border Circle { get; }
        public Image IconImage { get; }
        public WkIconSource IconSource { get; }
        public WkLabel NumberLabel { get; }
        public WkLabel TitleLabel { get; }
        public WkLabel SubtitleLabel { get; }
        public BoxView StateLayer { get; }
        public SfEffectsView Effects { get; }
        public WkPointerState Pointer { get; }
        public bool IsInteractive { get; set; }
    }
}
