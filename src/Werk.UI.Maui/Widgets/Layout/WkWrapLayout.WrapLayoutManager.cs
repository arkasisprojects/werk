using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;

namespace Werk.UI.Maui.Widgets.Layout;

public sealed partial class WkWrapLayout
{
    private sealed partial class WrapLayoutManager(WkWrapLayout layout) : LayoutManager(layout)
    {
        private readonly List<(IView Child, double Width, double Height)> _rowItems = [];

        public override Size Measure(double widthConstraint, double heightConstraint)
        {
            Thickness padding = layout.Padding;
            double hSpacing = Math.Max(0.0, layout.HorizontalSpacing);
            double vSpacing = Math.Max(0.0, layout.VerticalSpacing);
            double effectiveWidthConstraint =
                !double.IsNaN(Layout.Width) && Layout.Width >= 0.0
                    ? Math.Min(widthConstraint, Layout.Width)
                    : widthConstraint;
            double availableWidth = double.IsPositiveInfinity(effectiveWidthConstraint)
                ? double.PositiveInfinity
                : Math.Max(0.0, effectiveWidthConstraint - padding.HorizontalThickness);

            double x = 0.0;
            double y = 0.0;
            double rowHeight = 0.0;
            double maxRowWidth = 0.0;
            bool hasItemInRow = false;

            for (int i = 0; i < layout.Count; i++)
            {
                IView child = layout[i];
                if (child.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                Size desired = child.Measure(availableWidth, double.PositiveInfinity);
                double childWidth = !double.IsPositiveInfinity(availableWidth)
                    ? Math.Min(desired.Width, availableWidth)
                    : desired.Width;
                double nextX = hasItemInRow ? x + hSpacing + childWidth : childWidth;

                if (
                    hasItemInRow
                    && !double.IsPositiveInfinity(availableWidth)
                    && nextX > availableWidth
                )
                {
                    maxRowWidth = Math.Max(maxRowWidth, x);
                    y += rowHeight + vSpacing;
                    x = childWidth;
                    rowHeight = desired.Height;
                }
                else
                {
                    x = nextX;
                    rowHeight = Math.Max(rowHeight, desired.Height);
                }

                hasItemInRow = true;
            }

            maxRowWidth = Math.Max(maxRowWidth, x);
            double totalHeight = hasItemInRow ? y + rowHeight : 0.0;
            double measuredWidth = maxRowWidth + padding.HorizontalThickness;
            double measuredHeight = totalHeight + padding.VerticalThickness;
            double finalWidth = ResolveConstraints(
                widthConstraint,
                Layout.Width,
                measuredWidth,
                Layout.MinimumWidth,
                Layout.MaximumWidth
            );
            double finalHeight = ResolveConstraints(
                heightConstraint,
                Layout.Height,
                measuredHeight,
                Layout.MinimumHeight,
                Layout.MaximumHeight
            );

            return new Size(finalWidth, finalHeight);
        }

        public override Size ArrangeChildren(Rect bounds)
        {
            Thickness padding = layout.Padding;
            double hSpacing = Math.Max(0.0, layout.HorizontalSpacing);
            double vSpacing = Math.Max(0.0, layout.VerticalSpacing);
            double startX = bounds.X + padding.Left;
            double y = bounds.Y + padding.Top;
            double availableWidth = Math.Max(0.0, bounds.Width - padding.HorizontalThickness);

            _rowItems.Clear();
            double x = 0.0;
            double rowHeight = 0.0;

            void FlushRow()
            {
                double cursorX = startX;
                for (int i = 0; i < _rowItems.Count; i++)
                {
                    (IView item, double w, double h) = _rowItems[i];
                    double offsetY = y + ((rowHeight - h) * 0.5);
                    _ = item.Arrange(new Rect(cursorX, offsetY, w, h));
                    cursorX += w + hSpacing;
                }

                _rowItems.Clear();
            }

            for (int i = 0; i < layout.Count; i++)
            {
                IView child = layout[i];
                if (child.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                Size desired = child.DesiredSize;
                double childWidth =
                    availableWidth > 0.0 ? Math.Min(desired.Width, availableWidth) : desired.Width;
                double nextX = _rowItems.Count > 0 ? x + hSpacing + childWidth : childWidth;

                if (_rowItems.Count > 0 && nextX > availableWidth)
                {
                    FlushRow();
                    y += rowHeight + vSpacing;
                    x = 0.0;
                    rowHeight = 0.0;
                }

                if (_rowItems.Count > 0)
                {
                    x += hSpacing;
                }

                _rowItems.Add((child, childWidth, desired.Height));
                x += childWidth;
                rowHeight = Math.Max(rowHeight, desired.Height);
            }

            if (_rowItems.Count > 0)
            {
                FlushRow();
            }

            return bounds.Size;
        }
    }
}
