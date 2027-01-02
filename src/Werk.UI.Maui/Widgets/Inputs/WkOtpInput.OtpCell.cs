using Microsoft.Maui.Controls;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

public sealed partial class WkOtpInput
{
    private sealed partial record OtpCell(Border Border, WkLabel Label, BoxView Caret);
}
