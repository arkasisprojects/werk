namespace Werk.UI.Maui.Widgets.Inputs;

public sealed partial class WkMaskedTextField
{
    private readonly partial record struct MaskSlot(MaskSlotKind Kind, char Literal);
}
