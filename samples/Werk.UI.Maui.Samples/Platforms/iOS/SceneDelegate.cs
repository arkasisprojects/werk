using System.Diagnostics.CodeAnalysis;
using Foundation;
using Microsoft.Maui;

namespace Werk.UI.Maui.Samples.Platforms.iOS;

[SuppressMessage(
    "Naming",
    "CA1711",
    Justification = "The SceneDelegate class is required by the iOS platform and cannot be renamed."
)]
[Register("SceneDelegate")]
public sealed partial class SceneDelegate : MauiUISceneDelegate;
