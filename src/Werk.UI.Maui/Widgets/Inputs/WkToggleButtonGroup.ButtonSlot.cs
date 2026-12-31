using Microsoft.Maui.Controls;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

public sealed partial class WkToggleButtonGroup
{
    private sealed partial class ButtonSlot(
        WkToggleButtonItem item,
        Border container,
        SfEffectsView effects,
        BoxView stateLayer,
        WkIcon icon,
        WkLabel label
    )
    {
        public WkToggleButtonItem Item { get; } = item;
        public Border Container { get; } = container;
        public SfEffectsView Effects { get; } = effects;
        public BoxView StateLayer { get; } = stateLayer;
        public WkIcon Icon { get; } = icon;
        public WkLabel Label { get; } = label;
        public WkPointerState? Pointer { get; set; }
        public bool IsSelected { get; set; }
    }
}
