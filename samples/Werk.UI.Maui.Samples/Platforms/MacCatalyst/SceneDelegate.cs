using System.Diagnostics.CodeAnalysis;
using Foundation;
using Microsoft.Maui;

namespace Werk.UI.Maui.Samples.Platforms.MacCatalyst;

[SuppressMessage(
    "Naming",
    "CA1711",
    Justification = "The SceneDelegate class is required by the MacCatalyst platform and cannot be renamed."
)]
[Register("SceneDelegate")]
public sealed partial class SceneDelegate : MauiUISceneDelegate;
