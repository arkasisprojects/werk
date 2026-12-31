using Microsoft.Maui.Controls;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Werk.UI.Maui.Widgets.Layout;

public sealed partial class WkSplitView
{
    private UIElement? _capturedPlatformSurface;
    private Pointer? _capturedPointer;
    private PointerEventHandler? _pointerPressedHandler;
    private PointerEventHandler? _pointerMovedHandler;
    private PointerEventHandler? _pointerEndedHandler;

    partial void AttachPlatformDragCapture(ref bool handled)
    {
        DetachPlatformDragCapture();

        if (_dragSurface.Handler?.PlatformView is not UIElement element)
        {
            return;
        }

        _capturedPlatformSurface = element;
        _pointerPressedHandler ??= OnPlatformPointerPressed;
        _pointerMovedHandler ??= OnPlatformPointerMoved;
        _pointerEndedHandler ??= OnPlatformPointerEnded;

        element.AddHandler(
            UIElement.PointerPressedEvent,
            _pointerPressedHandler,
            handledEventsToo: true
        );
        element.AddHandler(
            UIElement.PointerMovedEvent,
            _pointerMovedHandler,
            handledEventsToo: true
        );
        element.AddHandler(
            UIElement.PointerReleasedEvent,
            _pointerEndedHandler,
            handledEventsToo: true
        );
        element.AddHandler(
            UIElement.PointerCanceledEvent,
            _pointerEndedHandler,
            handledEventsToo: true
        );
        element.AddHandler(
            UIElement.PointerCaptureLostEvent,
            _pointerEndedHandler,
            handledEventsToo: true
        );
        handled = true;
    }

    partial void DetachPlatformDragCapture()
    {
        if (_capturedPlatformSurface is null)
        {
            return;
        }

        ReleasePlatformDragCapture();

        if (_pointerPressedHandler is not null)
        {
            _capturedPlatformSurface.RemoveHandler(
                UIElement.PointerPressedEvent,
                _pointerPressedHandler
            );
        }

        if (_pointerMovedHandler is not null)
        {
            _capturedPlatformSurface.RemoveHandler(
                UIElement.PointerMovedEvent,
                _pointerMovedHandler
            );
        }

        if (_pointerEndedHandler is not null)
        {
            _capturedPlatformSurface.RemoveHandler(
                UIElement.PointerReleasedEvent,
                _pointerEndedHandler
            );
            _capturedPlatformSurface.RemoveHandler(
                UIElement.PointerCanceledEvent,
                _pointerEndedHandler
            );
            _capturedPlatformSurface.RemoveHandler(
                UIElement.PointerCaptureLostEvent,
                _pointerEndedHandler
            );
        }

        _capturedPlatformSurface = null;
    }

    partial void ReleasePlatformDragCapture()
    {
        if (_capturedPlatformSurface is not null && _capturedPointer is not null)
        {
            _capturedPlatformSurface.ReleasePointerCapture(_capturedPointer);
            _capturedPointer = null;
        }
    }

    private void OnPlatformPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (
            !IsEnabled
            || !IsResizable
            || _capturedPlatformSurface is null
            || _root.Handler?.PlatformView is not UIElement rootElement
        )
        {
            return;
        }

        PointerPoint point = e.GetCurrentPoint(rootElement);
        if (
            e.Pointer.PointerDeviceType == PointerDeviceType.Mouse
            && !point.Properties.IsLeftButtonPressed
        )
        {
            return;
        }

        double axis =
            Orientation == StackOrientation.Horizontal ? point.Position.X : point.Position.Y;
        BeginSplitterDrag(axis);
        if (_isDragging && _capturedPlatformSurface.CapturePointer(e.Pointer))
        {
            _capturedPointer = e.Pointer;
            e.Handled = true;
        }
    }

    private void OnPlatformPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (
            !_isDragging
            || !IsEnabled
            || !IsResizable
            || _capturedPointer is null
            || e.Pointer.PointerId != _capturedPointer.PointerId
            || _root.Handler?.PlatformView is not UIElement rootElement
        )
        {
            return;
        }

        Point pos = e.GetCurrentPoint(rootElement).Position;
        double axis = Orientation == StackOrientation.Horizontal ? pos.X : pos.Y;
        UpdateSplitterDrag(axis);
        e.Handled = true;
    }

    private void OnPlatformPointerEnded(object sender, PointerRoutedEventArgs e)
    {
        if (_capturedPointer is not null && e.Pointer.PointerId != _capturedPointer.PointerId)
        {
            return;
        }

        if (_isDragging || _capturedPointer is not null)
        {
            EndSplitterDrag();
        }
    }
}
