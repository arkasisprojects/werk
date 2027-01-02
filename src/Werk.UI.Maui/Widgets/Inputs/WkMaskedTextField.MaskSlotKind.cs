namespace Werk.UI.Maui.Widgets.Inputs;

public sealed partial class WkMaskedTextField
{
    private enum MaskSlotKind
    {
        Literal = 0,
        Digit = 1,
        Letter = 2,
        AlphaNumeric = 3,
    }
}
