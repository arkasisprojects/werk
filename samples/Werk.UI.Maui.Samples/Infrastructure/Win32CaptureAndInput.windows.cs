using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace Werk.UI.Maui.Samples.Infrastructure;

public static partial class Win32CaptureAndInput
{
    private const int Srccopy = 0x00CC0020;
    private const int BiRgb = 0;
    private const int DibRgbColors = 0;
    private const int SwRestore = 9;
    private const uint InputMouse = 0;
    private const uint InputKeyboard = 1;
    private const uint MouseEventMove = 0x0001;
    private const uint MouseEventLeftDown = 0x0002;
    private const uint MouseEventLeftUp = 0x0004;
    private const uint MouseEventRightDown = 0x0008;
    private const uint MouseEventRightUp = 0x0010;
    private const uint KeyEventExtendedKey = 0x0001;
    private const uint KeyEventKeyUp = 0x0002;
    private const uint KeyEventUnicode = 0x0004;

    public static void BringToFront(nint hwnd)
    {
        if (hwnd == 0)
        {
            return;
        }

        if (IsIconic(hwnd))
        {
            _ = ShowWindow(hwnd, SwRestore);
        }

        _ = SetForegroundWindow(hwnd);
    }

    public static ScreenRect GetWindowRectPhysical(nint hwnd)
    {
        return hwnd == 0 || !GetWindowRect(hwnd, out NativeRect rect)
            ? new ScreenRect(0, 0, 0, 0)
            : new ScreenRect(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    public static (int X, int Y) ClientToScreenPoint(nint hwnd, int clientX, int clientY)
    {
        NativePoint point = new() { X = clientX, Y = clientY };
        _ = ClientToScreen(hwnd, ref point);
        return (point.X, point.Y);
    }

    public static void MoveMouse(int screenX, int screenY)
    {
        _ = SetCursorPos(screenX, screenY);
        MoveMouseRelative(0, 0);
    }

    public static void MoveMouseRelative(int dx, int dy)
    {
        InputStruct move = new()
        {
            Type = InputMouse,
            Mouse = new MouseInput
            {
                Dx = dx,
                Dy = dy,
                Flags = MouseEventMove,
            },
        };
        _ = SendInput(1, [move], Marshal.SizeOf<InputStruct>());
    }

    public static void RightMouseDown()
    {
        InputStruct input = new()
        {
            Type = InputMouse,
            Mouse = new MouseInput { Flags = MouseEventRightDown },
        };
        _ = SendInput(1, [input], Marshal.SizeOf<InputStruct>());
    }

    public static void RightMouseUp()
    {
        InputStruct input = new()
        {
            Type = InputMouse,
            Mouse = new MouseInput { Flags = MouseEventRightUp },
        };
        _ = SendInput(1, [input], Marshal.SizeOf<InputStruct>());
    }

    public static void LeftMouseDown()
    {
        InputStruct input = new()
        {
            Type = InputMouse,
            Mouse = new MouseInput { Flags = MouseEventLeftDown },
        };
        _ = SendInput(1, [input], Marshal.SizeOf<InputStruct>());
    }

    public static void LeftMouseUp()
    {
        InputStruct input = new()
        {
            Type = InputMouse,
            Mouse = new MouseInput { Flags = MouseEventLeftUp },
        };
        _ = SendInput(1, [input], Marshal.SizeOf<InputStruct>());
    }

    public static void SendText(string text)
    {
        foreach (char ch in text)
        {
            InputStruct down = new()
            {
                Type = InputKeyboard,
                Keyboard = new KeyboardInput { ScanCode = ch, Flags = KeyEventUnicode },
            };
            InputStruct up = new()
            {
                Type = InputKeyboard,
                Keyboard = new KeyboardInput
                {
                    ScanCode = ch,
                    Flags = KeyEventUnicode | KeyEventKeyUp,
                },
            };
            _ = SendInput(2, [down, up], Marshal.SizeOf<InputStruct>());
        }
    }

    public static void SendVirtualKey(ushort vk)
    {
        ushort scan = (ushort)MapVirtualKeyW(vk, 0);
        uint extended = vk is >= 0x21 and <= 0x2E ? KeyEventExtendedKey : 0u;
        InputStruct down = new()
        {
            Type = InputKeyboard,
            Keyboard = new KeyboardInput
            {
                VirtualKey = vk,
                ScanCode = scan,
                Flags = extended,
            },
        };
        InputStruct up = new()
        {
            Type = InputKeyboard,
            Keyboard = new KeyboardInput
            {
                VirtualKey = vk,
                ScanCode = scan,
                Flags = extended | KeyEventKeyUp,
            },
        };
        _ = SendInput(2, [down, up], Marshal.SizeOf<InputStruct>());
    }

    public static SKBitmap CaptureRegion(ScreenRect region)
    {
        int width = Math.Max(1, region.Width);
        int height = Math.Max(1, region.Height);

        nint screenDc = GetDC(0);
        nint memDc = CreateCompatibleDC(screenDc);
        nint hBitmap = CreateCompatibleBitmap(screenDc, width, height);
        nint oldObj = SelectObject(memDc, hBitmap);

        try
        {
            _ = BitBlt(memDc, 0, 0, width, height, screenDc, region.X, region.Y, Srccopy);

            BitmapInfo info = new()
            {
                Header = new BitmapInfoHeader
                {
                    Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                    Width = width,
                    Height = -height,
                    Planes = 1,
                    BitCount = 32,
                    Compression = BiRgb,
                },
            };

            byte[] buffer = new byte[width * height * 4];
            _ = GetDIBits(memDc, hBitmap, 0, (uint)height, buffer, ref info, DibRgbColors);

            for (int i = 3; i < buffer.Length; i += 4)
            {
                buffer[i] = 255;
            }

            SKBitmap bitmap = new(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            Marshal.Copy(buffer, 0, bitmap.GetPixels(), buffer.Length);
            return bitmap;
        }
        finally
        {
            _ = SelectObject(memDc, oldObj);
            _ = DeleteObject(hBitmap);
            _ = DeleteDC(memDc);
            _ = ReleaseDC(0, screenDc);
        }
    }

    public static void SavePng(SKBitmap bitmap, string outputPath)
    {
        string? dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        using FileStream stream = File.Create(outputPath);
        data.SaveTo(stream);
    }

    public static double ComputeChangedPixelPercent(
        SKBitmap a,
        SKBitmap b,
        int channelThreshold = 6
    )
    {
        int width = Math.Min(a.Width, b.Width);
        int height = Math.Min(a.Height, b.Height);
        if (width <= 0 || height <= 0)
        {
            return 0.0;
        }

        ReadOnlySpan<byte> pa = a.GetPixelSpan();
        ReadOnlySpan<byte> pb = b.GetPixelSpan();
        int strideA = a.RowBytes;
        int strideB = b.RowBytes;

        long changed = 0;
        long total = (long)width * height;
        for (int y = 0; y < height; y++)
        {
            int rowA = y * strideA;
            int rowB = y * strideB;
            for (int x = 0; x < width; x++)
            {
                int iA = rowA + (x * 4);
                int iB = rowB + (x * 4);
                int db = Math.Abs(pa[iA] - pb[iB]);
                int dg = Math.Abs(pa[iA + 1] - pb[iB + 1]);
                int dr = Math.Abs(pa[iA + 2] - pb[iB + 2]);
                if (db > channelThreshold || dg > channelThreshold || dr > channelThreshold)
                {
                    changed++;
                }
            }
        }

        return Math.Round(changed * 100.0 / total, 3);
    }

    public static void SaveFilmstrip(
        IReadOnlyList<(string Label, SKBitmap Frame)> frames,
        string outputPath
    )
    {
        if (frames.Count == 0)
        {
            return;
        }

        const int headerHeight = 28;
        const int gap = 6;
        int cellWidth = Math.Max(140, frames[0].Frame.Width);
        int cellHeight = frames[0].Frame.Height;
        int totalWidth = (frames.Count * cellWidth) + ((frames.Count + 1) * gap);
        int totalHeight = headerHeight + cellHeight + (gap * 2);

        using SKBitmap sheet = new(
            totalWidth,
            totalHeight,
            SKColorType.Bgra8888,
            SKAlphaType.Opaque
        );
        using SKCanvas canvas = new(sheet);
        canvas.Clear(new SKColor(28, 32, 38));

        using SKPaint borderPaint = new()
        {
            Color = new SKColor(90, 100, 115),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1,
        };
        using SKPaint textPaint = new() { Color = SKColors.White, IsAntialias = true };
        using SKFont font = new() { Size = 13 };

        for (int i = 0; i < frames.Count; i++)
        {
            int x = gap + (i * (cellWidth + gap));
            int y = gap + headerHeight;
            (string label, SKBitmap frame) = frames[i];

            canvas.DrawText(label, x + 2, gap + 18, SKTextAlign.Left, font, textPaint);
            int drawX = x + ((cellWidth - frame.Width) / 2);
            using SKImage frameImage = SKImage.FromBitmap(frame);
            canvas.DrawImage(frameImage, drawX, y, SKSamplingOptions.Default);
            canvas.DrawRect(x, y, cellWidth, cellHeight, borderPaint);
        }

        SavePng(sheet, outputPath);
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint hwnd, out NativeRect rect);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ClientToScreen(nint hwnd, ref NativePoint point);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetCursorPos(int x, int y);

    [LibraryImport("user32.dll")]
    private static partial uint SendInput(uint nInputs, InputStruct[] pInputs, int cbSize);

    [LibraryImport("user32.dll")]
    private static partial uint MapVirtualKeyW(uint uCode, uint uMapType);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint hwnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint hwnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint hwnd, int nCmdShow);

    [LibraryImport("user32.dll")]
    private static partial nint GetDC(nint hwnd);

    [LibraryImport("user32.dll")]
    private static partial int ReleaseDC(nint hwnd, nint hdc);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleDC(nint hdc);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(nint hdc);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleBitmap(nint hdc, int cx, int cy);

    [LibraryImport("gdi32.dll")]
    private static partial nint SelectObject(nint hdc, nint h);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint hObject);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(
        nint hdcDest,
        int xDest,
        int yDest,
        int width,
        int height,
        nint hdcSrc,
        int xSrc,
        int ySrc,
        int rop
    );

    [LibraryImport("gdi32.dll")]
    private static partial int GetDIBits(
        nint hdc,
        nint hBitmap,
        uint start,
        uint lines,
        [Out] byte[] bits,
        ref BitmapInfo bmi,
        uint usage
    );
}
