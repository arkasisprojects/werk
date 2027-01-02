using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Werk.UI.Maui.Widgets.Layout;

public sealed partial class WkScreen
{
    private sealed partial class MaxWidthHost : ContentView, ICrossPlatformLayout
    {
        public double MaxContentWidth { get; set; } = double.PositiveInfinity;

        Size ICrossPlatformLayout.CrossPlatformMeasure(
            double widthConstraint,
            double heightConstraint
        )
        {
            if (Content is not IView content)
            {
                return Size.Zero;
            }

            double targetWidth =
                double.IsFinite(MaxContentWidth) && double.IsFinite(widthConstraint)
                    ? Math.Min(widthConstraint, MaxContentWidth)
                : double.IsFinite(MaxContentWidth) ? MaxContentWidth
                : widthConstraint;
            Size childSize = content.Measure(targetWidth, heightConstraint);
            double measuredWidth = double.IsFinite(widthConstraint)
                ? widthConstraint
                : Math.Min(childSize.Width, targetWidth);
            return new Size(measuredWidth, childSize.Height);
        }

        Size ICrossPlatformLayout.CrossPlatformArrange(Rect bounds)
        {
            if (Content is not IView content)
            {
                return bounds.Size;
            }

            double childWidth = double.IsFinite(MaxContentWidth)
                ? Math.Min(bounds.Width, MaxContentWidth)
                : bounds.Width;
            double childX = bounds.X + Math.Max(0.0, (bounds.Width - childWidth) / 2.0);
            _ = content.Arrange(new Rect(childX, bounds.Y, childWidth, bounds.Height));
            return bounds.Size;
        }
    }
}
