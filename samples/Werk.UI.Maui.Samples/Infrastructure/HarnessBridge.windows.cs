using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using SkiaSharp;
using Windows.Foundation;
using WinUiControl = Microsoft.UI.Xaml.Controls.Control;
using WinUiScrollViewer = Microsoft.UI.Xaml.Controls.ScrollViewer;
using WinUiWindow = Microsoft.UI.Xaml.Window;

namespace Werk.UI.Maui.Samples.Infrastructure;

public sealed partial class HarnessBridge : IDisposable
{
    public const string Prefix = "http://127.0.0.1:51987/";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly WinUiWindow _platformWindow;
    private readonly nint _hwnd;
    private readonly SamplesShell _shell;
    private readonly SamplesShellPage _shellPage;
    private readonly Action<AppTheme> _setTheme;
    private readonly Func<AppTheme> _getTheme;
    private readonly Action<string> _setPalette;
    private readonly Func<string> _getPalette;
    private readonly HttpListener _listener = new();
    private readonly CancellationTokenSource _cts = new();

    public HarnessBridge(
        Microsoft.Maui.Controls.Window mauiWindow,
        WinUiWindow platformWindow,
        nint hwnd,
        SamplesShell shell,
        SamplesShellPage shellPage,
        Action<AppTheme> setTheme,
        Func<AppTheme> getTheme,
        Action<string> setPalette,
        Func<string> getPalette
    )
    {
        _ = mauiWindow;
        _platformWindow = platformWindow;
        _hwnd = hwnd;
        _shell = shell;
        _shellPage = shellPage;
        _setTheme = setTheme;
        _getTheme = getTheme;
        _setPalette = setPalette;
        _getPalette = getPalette;
        _listener.Prefixes.Add(Prefix);
    }

    public void Start()
    {
        _listener.Start();
        _ = Task.Run(ListenLoopAsync);
    }

    public void Dispose()
    {
        _cts.Cancel();
        try
        {
            _listener.Stop();
            _listener.Close();
        }
        catch (ObjectDisposedException) { }
        catch (HttpListenerException) { }

        _cts.Dispose();
    }

    private async Task ListenLoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            HttpListenerContext? context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (HttpListenerException)
            {
                break;
            }

            _ = Task.Run(() => HandleRequestAsync(context));
        }
    }

    private async Task HandleRequestAsync(HttpListenerContext context)
    {
        try
        {
            string path = context.Request.Url?.AbsolutePath.ToLowerInvariant() ?? "/";
            System.Collections.Specialized.NameValueCollection query = context.Request.QueryString;

            object result = path switch
            {
                "/health" => await HandleHealthAsync(),
                "/pages" => HandlePages(),
                "/navigate" => await HandleNavigateAsync(query["page"], query["theme"]),
                "/flyout" => await HandleFlyoutAsync(query["open"]),
                "/tab" => await HandleTabAsync(query["name"]),
                "/palette" => await HandlePaletteAsync(query["name"], query["theme"]),
                "/state" => await ReadStateAsync(),
                "/scroll" => await HandleScrollAsync(query["y"]),
                "/capture" => await HandleCaptureAsync(
                    query["out"],
                    query["target"],
                    ParseInt(query["pad"], 16)
                ),
                "/filmstrip" => await HandleFilmstripAsync(
                    query["out"],
                    query["target"],
                    ParseInt(query["frames"], 8),
                    ParseInt(query["intervalMs"], 90),
                    ParseInt(query["pad"], 16)
                ),
                "/input/hover-capture" => await HandleHoverCaptureAsync(
                    query["target"],
                    query["out"],
                    ParseInt(query["pad"], 24),
                    ParseInt(query["clickXOffset"], 0),
                    ParseInt(query["clickYOffset"], 0)
                ),
                "/input/click" => await HandleClickAsync(
                    query["target"],
                    query["x"],
                    query["y"],
                    ParseInt(query["clickXOffset"], 0),
                    ParseInt(query["clickYOffset"], 0),
                    ParseInt(query["holdMs"], 60)
                ),
                "/input/rightclick" => await HandleRightClickAsync(
                    query["target"],
                    query["x"],
                    query["y"],
                    ParseInt(query["clickXOffset"], 0),
                    ParseInt(query["clickYOffset"], 0)
                ),
                "/input/drag" => await HandleDragAsync(
                    query["target"],
                    query["fromPctX"],
                    query["fromPctY"],
                    query["toPctX"],
                    query["toPctY"],
                    query["x1"],
                    query["y1"],
                    query["x2"],
                    query["y2"],
                    ParseInt(query["steps"], 12),
                    ParseInt(query["stepDelayMs"], 25)
                ),
                "/input/move" => HandleMove(ParseInt(query["x"], 0), ParseInt(query["y"], 0)),
                "/input/type" => HandleType(query["text"] ?? string.Empty),
                "/input/key" => await HandleKeyAsync((ushort)ParseInt(query["vk"], 9)),
                "/shutdown" => HandleShutdown(),
                _ => new { error = $"Unknown endpoint: {path}" },
            };

            int statusCode =
                path == "/health"
                || !(
                    result.ToString()?.Contains("Unknown endpoint", StringComparison.Ordinal)
                    ?? false
                )
                    ? 200
                    : 404;
            await WriteJsonAsync(context.Response, statusCode, result);
        }
        catch (Exception ex)
        {
            await WriteJsonAsync(
                context.Response,
                500,
                new
                {
                    error = ex.GetType().Name,
                    message = ex.Message,
                    stack = ex.StackTrace,
                }
            );
        }
    }

    private async Task<object> HandleHealthAsync()
    {
        string activePage = await MainThread.InvokeOnMainThreadAsync(() =>
            _shellPage.ActivePage?.PageId ?? string.Empty
        );
        AppTheme theme = await MainThread.InvokeOnMainThreadAsync(_getTheme);
        string palette = await MainThread.InvokeOnMainThreadAsync(_getPalette);
        return new
        {
            ok = true,
            pid = Environment.ProcessId,
            hwnd = _hwnd.ToInt64(),
            windowRect = Win32CaptureAndInput.GetWindowRectPhysical(_hwnd),
            activePage,
            theme = theme.ToString(),
            palette,
        };
    }

    private object[] HandlePages()
    {
        return
        [
            .. _shellPage.Pages.Select(p => new
            {
                id = p.PageId,
                category = p.Category,
                title = p.Title,
            }),
        ];
    }

    private async Task<object> HandleNavigateAsync(string? pageId, string? themeText)
    {
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (Enum.TryParse<AppTheme>(themeText, ignoreCase: true, out AppTheme parsedTheme))
            {
                _setTheme(parsedTheme);
            }

            if (!string.IsNullOrWhiteSpace(pageId))
            {
                _shell.EnsureControlsTabVisible();
                _shellPage.NavigateTo(pageId);
            }
        });

        await Task.Delay(300);
        return await ReadStateAsync();
    }

    private async Task<object> HandleFlyoutAsync(string? openText)
    {
        bool open = bool.TryParse(openText, out bool parsed) && parsed;
        await MainThread.InvokeOnMainThreadAsync(() => _shell.FlyoutIsPresented = open);
        await Task.Delay(300);
        return new { open };
    }

    private async Task<object> HandleTabAsync(string? tabName)
    {
        await MainThread.InvokeOnMainThreadAsync(() => _shell.SelectTab(tabName));
        await Task.Delay(300);
        return new { tab = tabName ?? "controls" };
    }

    private async Task<object> HandlePaletteAsync(string? paletteName, string? themeText)
    {
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (Enum.TryParse<AppTheme>(themeText, ignoreCase: true, out AppTheme parsedTheme))
            {
                _setTheme(parsedTheme);
            }

            _setPalette(paletteName ?? "default");
        });

        await Task.Delay(250);
        return await ReadStateAsync();
    }

    private async Task<object> HandleScrollAsync(string? yText)
    {
        double targetY = double.TryParse(
            yText,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out double parsed
        )
            ? parsed
            : 0.0;

        double actualY = await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            ScrollView? sv = _shellPage.ActivePage?.PrimaryScrollView;
            if (sv is null)
            {
                return 0.0;
            }

            if (sv.Handler?.PlatformView is WinUiScrollViewer nativeSv)
            {
                _ = nativeSv.ChangeView(null, targetY, null, disableAnimation: true);
            }
            else
            {
                await sv.ScrollToAsync(0.0, targetY, animated: false);
            }

            return sv.ScrollY;
        });

        await Task.Delay(120);
        double settledY = await MainThread.InvokeOnMainThreadAsync(() =>
        {
            ScrollView? sv = _shellPage.ActivePage?.PrimaryScrollView;
            return sv?.Handler?.PlatformView is WinUiScrollViewer nativeSv
                ? nativeSv.VerticalOffset
                : sv?.ScrollY ?? actualY;
        });
        return new { requestedY = targetY, scrollY = Math.Round(settledY, 2) };
    }

    private async Task<object> HandleCaptureAsync(string? outputPath, string? targetId, int pad)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            return new { error = "Missing 'out' parameter." };
        }

        Win32CaptureAndInput.BringToFront(_hwnd);
        await Task.Delay(120);

        ScreenRect region = await ResolveCaptureRegionAsync(targetId, pad);
        using SKBitmap bitmap = Win32CaptureAndInput.CaptureRegion(region);
        Win32CaptureAndInput.SavePng(bitmap, outputPath);
        return new { path = outputPath, region };
    }

    private async Task<object> HandleFilmstripAsync(
        string? outputPath,
        string? targetId,
        int frameCount,
        int intervalMs,
        int pad
    )
    {
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            return new { error = "Missing 'out' parameter." };
        }

        frameCount = Math.Clamp(frameCount, 2, 16);
        intervalMs = Math.Clamp(intervalMs, 30, 500);

        Win32CaptureAndInput.BringToFront(_hwnd);
        await Task.Delay(120);

        ScreenRect region = await ResolveCaptureRegionAsync(targetId, pad);
        List<(string Label, SKBitmap Frame)> frames = [];
        Stopwatch sw = Stopwatch.StartNew();

        try
        {
            for (int i = 0; i < frameCount; i++)
            {
                long elapsed = sw.ElapsedMilliseconds;
                SKBitmap frame = Win32CaptureAndInput.CaptureRegion(region);
                frames.Add(($"F{i} {elapsed}ms", frame));
                if (i + 1 < frameCount)
                {
                    await Task.Delay(intervalMs);
                }
            }

            List<double> diffsFromFirst = [];
            for (int i = 1; i < frames.Count; i++)
            {
                diffsFromFirst.Add(
                    Win32CaptureAndInput.ComputeChangedPixelPercent(
                        frames[0].Frame,
                        frames[i].Frame
                    )
                );
            }

            Win32CaptureAndInput.SaveFilmstrip(frames, outputPath);
            double maxDiff = diffsFromFirst.Count > 0 ? diffsFromFirst.Max() : 0.0;
            return new
            {
                path = outputPath,
                region,
                frameCount,
                intervalMs,
                diffsFromFirst,
                maxDiffPct = maxDiff,
                anyChange = maxDiff > 0.05,
            };
        }
        finally
        {
            foreach ((_, SKBitmap frame) in frames)
            {
                frame.Dispose();
            }
        }
    }

    private async Task<object> HandleHoverCaptureAsync(
        string? targetId,
        string? outputPath,
        int pad,
        int clickXOffset,
        int clickYOffset
    )
    {
        if (string.IsNullOrWhiteSpace(targetId) || string.IsNullOrWhiteSpace(outputPath))
        {
            return new { error = "Missing 'target' or 'out' parameter." };
        }

        Win32CaptureAndInput.BringToFront(_hwnd);
        await Task.Delay(150);

        (int parkX, int parkY) = GetNeutralPoint();
        Win32CaptureAndInput.MoveMouse(parkX, parkY);
        await Task.Delay(150);

        StateSnapshot before = await ReadStateSnapshotAsync();
        if (!before.Targets.TryGetValue(targetId, out ScreenRect targetRect))
        {
            return new { error = $"Target '{targetId}' not found." };
        }

        ScreenRect windowRect = Win32CaptureAndInput.GetWindowRectPhysical(_hwnd);
        ScreenRect captureRect = ExpandAndClamp(targetRect, pad, windowRect);
        int clickX = targetRect.CenterX + clickXOffset;
        int clickY = targetRect.CenterY + clickYOffset;

        List<(string Label, SKBitmap Frame)> frames = [];
        try
        {
            frames.Add(("0 Rest", Win32CaptureAndInput.CaptureRegion(captureRect)));

            Win32CaptureAndInput.MoveMouse(clickX, clickY);
            await Task.Delay(200);
            frames.Add(("1 Hover", Win32CaptureAndInput.CaptureRegion(captureRect)));

            Win32CaptureAndInput.LeftMouseDown();
            await Task.Delay(90);
            frames.Add(("2 Pressed", Win32CaptureAndInput.CaptureRegion(captureRect)));

            Win32CaptureAndInput.LeftMouseUp();
            await Task.Delay(50);
            frames.Add(("3 Release", Win32CaptureAndInput.CaptureRegion(captureRect)));

            Win32CaptureAndInput.MoveMouse(parkX, parkY);
            await Task.Delay(380);
            frames.Add(("4 Settled", Win32CaptureAndInput.CaptureRegion(captureRect)));

            StateSnapshot after = await ReadStateSnapshotAsync();
            Win32CaptureAndInput.SaveFilmstrip(frames, outputPath);

            double restToHover = Win32CaptureAndInput.ComputeChangedPixelPercent(
                frames[0].Frame,
                frames[1].Frame
            );
            double hoverToPressed = Win32CaptureAndInput.ComputeChangedPixelPercent(
                frames[1].Frame,
                frames[2].Frame
            );
            double restToPressed = Win32CaptureAndInput.ComputeChangedPixelPercent(
                frames[0].Frame,
                frames[2].Frame
            );
            double restToRelease = Win32CaptureAndInput.ComputeChangedPixelPercent(
                frames[0].Frame,
                frames[3].Frame
            );
            double restToSettled = Win32CaptureAndInput.ComputeChangedPixelPercent(
                frames[0].Frame,
                frames[4].Frame
            );

            return new
            {
                path = outputPath,
                target = targetId,
                targetRect,
                clickPoint = new { x = clickX, y = clickY },
                restToHoverDiffPct = restToHover,
                hoverToPressedDiffPct = hoverToPressed,
                restToPressedDiffPct = restToPressed,
                restToReleaseDiffPct = restToRelease,
                restToSettledDiffPct = restToSettled,
                scrollBefore = before.ScrollY,
                scrollAfter = after.ScrollY,
                scrollDelta = Math.Round(after.ScrollY - before.ScrollY, 2),
                focusedBefore = before.Focused,
                focusedAfter = after.Focused,
                diagnosticsBefore = before.Diagnostics,
                diagnosticsAfter = after.Diagnostics,
            };
        }
        finally
        {
            foreach ((_, SKBitmap frame) in frames)
            {
                frame.Dispose();
            }
        }
    }

    private async Task<object> HandleClickAsync(
        string? targetId,
        string? xText,
        string? yText,
        int clickXOffset,
        int clickYOffset,
        int holdMs
    )
    {
        Win32CaptureAndInput.BringToFront(_hwnd);
        await Task.Delay(80);

        int clickX;
        int clickY;
        if (!string.IsNullOrWhiteSpace(targetId))
        {
            StateSnapshot snap = await ReadStateSnapshotAsync();
            if (!snap.Targets.TryGetValue(targetId, out ScreenRect rect))
            {
                return new { error = $"Target '{targetId}' not found." };
            }

            clickX = rect.CenterX + clickXOffset;
            clickY = rect.CenterY + clickYOffset;
        }
        else
        {
            clickX = ParseInt(xText, 0);
            clickY = ParseInt(yText, 0);
        }

        Win32CaptureAndInput.MoveMouse(clickX, clickY);
        await Task.Delay(50);
        Win32CaptureAndInput.LeftMouseDown();
        await Task.Delay(Math.Clamp(holdMs, 20, 500));
        Win32CaptureAndInput.LeftMouseUp();
        await Task.Delay(200);

        return await ReadStateAsync();
    }

    private async Task<object> HandleRightClickAsync(
        string? targetId,
        string? xText,
        string? yText,
        int clickXOffset,
        int clickYOffset
    )
    {
        Win32CaptureAndInput.BringToFront(_hwnd);
        await Task.Delay(80);

        int clickX;
        int clickY;
        if (!string.IsNullOrWhiteSpace(targetId))
        {
            StateSnapshot snap = await ReadStateSnapshotAsync();
            if (!snap.Targets.TryGetValue(targetId, out ScreenRect rect))
            {
                return new { error = $"Target '{targetId}' not found." };
            }

            clickX = rect.CenterX + clickXOffset;
            clickY = rect.CenterY + clickYOffset;
        }
        else
        {
            clickX = ParseInt(xText, 0);
            clickY = ParseInt(yText, 0);
        }

        Win32CaptureAndInput.MoveMouse(clickX, clickY);
        await Task.Delay(50);
        Win32CaptureAndInput.RightMouseDown();
        await Task.Delay(60);
        Win32CaptureAndInput.RightMouseUp();
        await Task.Delay(250);

        return await ReadStateAsync();
    }

    private async Task<object> HandleDragAsync(
        string? targetId,
        string? fromPctXText,
        string? fromPctYText,
        string? toPctXText,
        string? toPctYText,
        string? x1Text,
        string? y1Text,
        string? x2Text,
        string? y2Text,
        int steps,
        int stepDelayMs
    )
    {
        Win32CaptureAndInput.BringToFront(_hwnd);
        await Task.Delay(80);

        int startX;
        int startY;
        int endX;
        int endY;
        if (!string.IsNullOrWhiteSpace(targetId))
        {
            StateSnapshot snap = await ReadStateSnapshotAsync();
            if (!snap.Targets.TryGetValue(targetId, out ScreenRect rect))
            {
                return new { error = $"Target '{targetId}' not found." };
            }

            double fromPctX = ParseDouble(fromPctXText, 0.2);
            double fromPctY = ParseDouble(fromPctYText, 0.5);
            double toPctX = ParseDouble(toPctXText, 0.8);
            double toPctY = ParseDouble(toPctYText, 0.5);
            startX = rect.X + (int)Math.Round(rect.Width * Math.Clamp(fromPctX, 0.0, 1.0));
            startY = rect.Y + (int)Math.Round(rect.Height * Math.Clamp(fromPctY, 0.0, 1.0));
            endX = rect.X + (int)Math.Round(rect.Width * Math.Clamp(toPctX, 0.0, 1.0));
            endY = rect.Y + (int)Math.Round(rect.Height * Math.Clamp(toPctY, 0.0, 1.0));
        }
        else
        {
            startX = ParseInt(x1Text, 0);
            startY = ParseInt(y1Text, 0);
            endX = ParseInt(x2Text, 0);
            endY = ParseInt(y2Text, 0);
        }

        steps = Math.Clamp(steps, 2, 40);
        stepDelayMs = Math.Clamp(stepDelayMs, 10, 150);

        Win32CaptureAndInput.MoveMouse(startX, startY);
        await Task.Delay(80);
        Win32CaptureAndInput.LeftMouseDown();
        await Task.Delay(60);

        int prevX = startX;
        int prevY = startY;
        for (int i = 1; i <= steps; i++)
        {
            double t = (double)i / steps;
            int x = startX + (int)Math.Round((endX - startX) * t);
            int y = startY + (int)Math.Round((endY - startY) * t);
            Win32CaptureAndInput.MoveMouseRelative(x - prevX, y - prevY);
            prevX = x;
            prevY = y;
            await Task.Delay(stepDelayMs);
        }

        Win32CaptureAndInput.LeftMouseUp();
        await Task.Delay(200);

        return await ReadStateAsync();
    }

    private object HandleMove(int x, int y)
    {
        Win32CaptureAndInput.BringToFront(_hwnd);
        Win32CaptureAndInput.MoveMouse(x, y);
        return new
        {
            ok = true,
            x,
            y,
        };
    }

    private object HandleType(string text)
    {
        Win32CaptureAndInput.BringToFront(_hwnd);
        Win32CaptureAndInput.SendText(text);
        return new { ok = true, text };
    }

    private async Task<object> HandleKeyAsync(ushort vk)
    {
        Win32CaptureAndInput.BringToFront(_hwnd);
        Win32CaptureAndInput.SendVirtualKey(vk);
        await Task.Delay(25);
        return new { ok = true, vk };
    }

    private object HandleShutdown()
    {
        _ = MainThread.InvokeOnMainThreadAsync(() =>
        {
            _platformWindow.Close();
            Microsoft.Maui.Controls.Application.Current?.Quit();
        });
        return new { ok = true, shuttingDown = true };
    }

    private (int X, int Y) GetNeutralPoint()
    {
        ScreenRect wr = Win32CaptureAndInput.GetWindowRectPhysical(_hwnd);
        return (wr.X + wr.Width - 20, wr.Y + 48);
    }

    private async Task<ScreenRect> ResolveCaptureRegionAsync(string? targetId, int pad)
    {
        ScreenRect windowRect = Win32CaptureAndInput.GetWindowRectPhysical(_hwnd);
        if (string.IsNullOrWhiteSpace(targetId))
        {
            return windowRect;
        }

        StateSnapshot snap = await ReadStateSnapshotAsync();
        return snap.Targets.TryGetValue(targetId, out ScreenRect rect)
            ? ExpandAndClamp(rect, pad, windowRect)
            : windowRect;
    }

    private static ScreenRect ExpandAndClamp(ScreenRect rect, int pad, ScreenRect bounds)
    {
        int x1 = Math.Max(bounds.X, rect.X - pad);
        int y1 = Math.Max(bounds.Y, rect.Y - pad);
        int x2 = Math.Min(bounds.X + bounds.Width, rect.X + rect.Width + pad);
        int y2 = Math.Min(bounds.Y + bounds.Height, rect.Y + rect.Height + pad);
        return new ScreenRect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private async Task<object> ReadStateAsync()
    {
        StateSnapshot snap = await ReadStateSnapshotAsync();
        return new
        {
            page = snap.PageId,
            theme = snap.Theme,
            palette = snap.Palette,
            scrollY = snap.ScrollY,
            focused = snap.Focused,
            diagnostics = snap.Diagnostics,
            targets = snap.Targets,
        };
    }

    private Task<StateSnapshot> ReadStateSnapshotAsync()
    {
        return MainThread.InvokeOnMainThreadAsync(() =>
        {
            ISamplePage? page = _shellPage.ActivePage;
            Dictionary<string, ScreenRect> targets = [];
            if (page is not null)
            {
                foreach ((string key, VisualElement element) in page.Targets)
                {
                    if (TryGetScreenRect(element, out ScreenRect rect))
                    {
                        targets[key] = rect;
                    }
                }
            }

            double scrollY = 0.0;
            if (page?.PrimaryScrollView is { } sv)
            {
                scrollY = sv.Handler?.PlatformView is WinUiScrollViewer nativeSv
                    ? nativeSv.VerticalOffset
                    : sv.ScrollY;
            }

            object? focused = null;
            if (
                _platformWindow.Content is FrameworkElement root
                && root.XamlRoot is { } xamlRoot
                && FocusManager.GetFocusedElement(xamlRoot) is { } fe
            )
            {
                focused = new
                {
                    type = fe.GetType().FullName,
                    name = (fe as FrameworkElement)?.Name ?? string.Empty,
                    focusState = (fe as WinUiControl)?.FocusState.ToString() ?? "Unknown",
                };
            }

            Dictionary<string, object?> diag = page is not null ? new(page.Diagnostics) : [];

            return new StateSnapshot(
                page?.PageId ?? string.Empty,
                _getTheme().ToString(),
                _getPalette(),
                Math.Round(scrollY, 2),
                focused,
                diag,
                targets
            );
        });
    }

    private bool TryGetScreenRect(VisualElement element, out ScreenRect rect)
    {
        rect = default;
        if (
            element.Handler?.PlatformView is not FrameworkElement fe
            || fe.XamlRoot is null
            || fe.ActualWidth <= 0
            || fe.ActualHeight <= 0
        )
        {
            return false;
        }

        double scale = fe.XamlRoot.RasterizationScale;
        Point originDip = fe.TransformToVisual(null).TransformPoint(new Point(0, 0));
        (int screenX, int screenY) = Win32CaptureAndInput.ClientToScreenPoint(
            _hwnd,
            (int)Math.Round(originDip.X * scale),
            (int)Math.Round(originDip.Y * scale)
        );
        int width = Math.Max(1, (int)Math.Round(fe.ActualWidth * scale));
        int height = Math.Max(1, (int)Math.Round(fe.ActualHeight * scale));
        rect = new ScreenRect(screenX, screenY, width, height);
        return true;
    }

    private static int ParseInt(string? value, int fallback)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)
            ? v
            : fallback;
    }

    private static double ParseDouble(string? value, double fallback)
    {
        return double.TryParse(
            value,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out double v
        )
            ? v
            : fallback;
    }

    private static async Task WriteJsonAsync(
        HttpListenerResponse response,
        int statusCode,
        object payload
    )
    {
        byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, JsonOptions));
        response.StatusCode = statusCode;
        response.ContentType = "application/json; charset=utf-8";
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes);
        response.OutputStream.Close();
    }
}
