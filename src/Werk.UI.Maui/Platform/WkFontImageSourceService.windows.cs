using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Platform;
using Werk.UI.Maui.Theme;
using Windows.ApplicationModel;
using Windows.UI.Text;
using MauiColors = Microsoft.Maui.Graphics.Colors;
using WinUiColor = Windows.UI.Color;
using WinUiColors = Microsoft.UI.Colors;
using WinUiDispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue;
using WinUiFontWeight = Windows.UI.Text.FontWeight;
using WinUiImageSource = Microsoft.UI.Xaml.Media.ImageSource;

namespace Werk.UI.Maui.Platform;

/// <summary>
/// Windows Win2D-backed <see cref="IImageSourceService{T}"/> that renders <see cref="IFontImageSource"/> glyphs to <see cref="CanvasImageSource"/> instances on the UI thread with in-memory caching.
/// </summary>
/// <param name="fontManager">Font manager used to resolve fallback font families and effective font sizes.</param>
/// <param name="logger">Optional logger for device-loss recovery warnings and base service diagnostics.</param>
public sealed partial class WkFontImageSourceService(
    IFontManager fontManager,
    ILogger<WkFontImageSourceService>? logger = null
) : ImageSourceService(logger), IImageSourceService<IFontImageSource>
{
    private const float BaseDpi = 96.0f;
    private const float DefaultEmSize = 30.0f;
    private const float MaxRenderScale = 4.0f;
    private const int MaxCacheEntries = 512;
    private const string AppPackagePrefix = "ms-appx:///";

    private static readonly bool _isPackagedApp = DetectPackagedApp();
    private static readonly ConcurrentDictionary<string, string> _fontSourceCache = new(
        StringComparer.Ordinal
    );
    private static readonly Dictionary<string, (string FileName, string FamilyName)> _appFonts =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [FontNames.GoogleSans] = ("GoogleSans-Regular.ttf", "Google Sans"),
            [FontNames.GoogleSansMedium] = ("GoogleSans-Medium.ttf", "Google Sans Medium"),
            [FontNames.GoogleSansCode] = ("GoogleSansCode-Regular.ttf", "Google Sans Code"),
            [FontNames.MaterialSymbolsRounded] = (
                "MaterialSymbolsRounded-Regular.ttf",
                "Material Symbols Rounded"
            ),
            [FontNames.MaterialSymbolsRoundedFilled] = (
                "MaterialSymbolsRoundedFilled-Regular.ttf",
                "Material Symbols Rounded Filled"
            ),
        };

    private readonly Dictionary<string, CanvasImageSource> _imageCache = [];
    private CanvasDevice? _cachedDevice;

    /// <summary>
    /// Creates a <see cref="WkFontImageSourceService"/> using services resolved from <paramref name="services"/>.
    /// </summary>
    /// <param name="services">The service provider supplying the required <see cref="IFontManager"/> and optional <see cref="ILoggerFactory"/>.</param>
    /// <returns>A new <see cref="WkFontImageSourceService"/> instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <see cref="IFontManager"/> is not registered in <paramref name="services"/>.</exception>
    public static WkFontImageSourceService Create(IServiceProvider services)
    {
        return new WkFontImageSourceService(
            services.GetRequiredService<IFontManager>(),
            services.GetService<ILoggerFactory>()?.CreateLogger<WkFontImageSourceService>()
        );
    }

    /// <summary>
    /// Renders <paramref name="imageSource"/> when it implements <see cref="IFontImageSource"/>; otherwise returns <see langword="null"/>.
    /// </summary>
    /// <param name="imageSource">The image source to resolve.</param>
    /// <param name="scale">Requested display scale factor. Non-positive or non-finite values default to <c>1.0</c>, and values are clamped to the range <c>1.0</c>–<c>4.0</c>.</param>
    /// <param name="cancellationToken">Token observed before rendering; returns <see langword="null"/> without throwing if cancellation is already requested.</param>
    /// <returns>A task resolving to the rendered image source result, or <see langword="null"/> if <paramref name="imageSource"/> is not a font image source, has an empty glyph, or cancellation was requested.</returns>
    public override Task<IImageSourceServiceResult<WinUiImageSource>?> GetImageSourceAsync(
        IImageSource imageSource,
        float scale = 1.0f,
        CancellationToken cancellationToken = default
    )
    {
        return imageSource is IFontImageSource fontImageSource
            ? GetImageSourceAsync(fontImageSource, scale, cancellationToken)
            : Task.FromResult<IImageSourceServiceResult<WinUiImageSource>?>(null);
    }

    /// <summary>
    /// Renders the glyph described by <paramref name="imageSource"/> using Win2D on the UI thread, retrying once if the shared graphics device is lost.
    /// </summary>
    /// <param name="imageSource">The font image source describing the glyph, font, and color.</param>
    /// <param name="scale">Requested display scale factor. Non-positive or non-finite values default to <c>1.0</c>, and values are clamped to the range <c>1.0</c>–<c>4.0</c>.</param>
    /// <param name="cancellationToken">Token checked before dispatch and on the UI thread; returns <see langword="null"/> without throwing if cancellation is requested.</param>
    /// <returns>A task resolving to a cached or newly rendered resolution-dependent image source result, or <see langword="null"/> when the glyph is empty or cancellation was requested.</returns>
    /// <remarks>
    /// Returned results pass a <see langword="null"/> dispose callback because rendered <see cref="CanvasImageSource"/> instances are retained in an internal cache (cleared after 512 entries or when the shared <see cref="CanvasDevice"/> changes).
    /// </remarks>
    public Task<IImageSourceServiceResult<WinUiImageSource>?> GetImageSourceAsync(
        IFontImageSource imageSource,
        float scale = 1.0f,
        CancellationToken cancellationToken = default
    )
    {
        return cancellationToken.IsCancellationRequested || string.IsNullOrEmpty(imageSource.Glyph)
                ? Task.FromResult<IImageSourceServiceResult<WinUiImageSource>?>(null)
            : WinUiDispatcherQueue.GetForCurrentThread() is not null
                ? Task.FromResult<IImageSourceServiceResult<WinUiImageSource>?>(
                    RenderOnUiThread(imageSource, scale)
                )
            : MainThread.InvokeOnMainThreadAsync<IImageSourceServiceResult<WinUiImageSource>?>(() =>
                cancellationToken.IsCancellationRequested
                    ? null
                    : RenderOnUiThread(imageSource, scale)
            );
    }

    private static bool DetectPackagedApp()
    {
        try
        {
            _ = Package.Current.Id;
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (COMException)
        {
            return false;
        }
    }

    private static string? ResolveAppFontUri(string fileName, string family)
    {
        if (_isPackagedApp)
        {
            string packagedPath = Path.Combine(Package.Current.InstalledLocation.Path, fileName);
            return File.Exists(packagedPath) ? $"{AppPackagePrefix}{fileName}#{family}" : null;
        }

        string flatPath = Path.Combine(AppContext.BaseDirectory, fileName);
        if (File.Exists(flatPath))
        {
            return $"{new Uri(flatPath).AbsoluteUri}#{family}";
        }

        string nestedPath = Path.Combine(AppContext.BaseDirectory, "Resources", "Fonts", fileName);
        return File.Exists(nestedPath) ? $"{new Uri(nestedPath).AbsoluteUri}#{family}" : null;
    }

    private static float ResolveRenderScale(float requestedScale)
    {
        float safeRequested =
            float.IsFinite(requestedScale) && requestedScale > 0.0f ? requestedScale : 1.0f;
        return Math.Clamp(safeRequested, 1.0f, MaxRenderScale);
    }

    private static WinUiColor ResolveGlyphColor(IFontImageSource imageSource)
    {
        Microsoft.Maui.Graphics.Color fallback =
            Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark
                ? MauiColors.White
                : MauiColors.Black;
        return (
            imageSource.Color
            ?? Widgets.Primitives.WkToneResources.ResolveColor(ColorKeys.OnSurface, fallback)
        ).ToWindowsColor();
    }

    private static CanvasImageSource RenderWithDevice(
        CanvasDevice device,
        string glyph,
        string fontSource,
        float emSize,
        WinUiFontWeight fontWeight,
        FontStyle fontStyle,
        float effectiveScale,
        WinUiColor glyphColor
    )
    {
        using CanvasTextFormat format = new()
        {
            FontFamily = fontSource,
            FontSize = emSize,
            FontWeight = fontWeight,
            FontStyle = fontStyle,
            HorizontalAlignment = CanvasHorizontalAlignment.Center,
            VerticalAlignment = CanvasVerticalAlignment.Center,
            WordWrapping = CanvasWordWrapping.NoWrap,
            Options = CanvasDrawTextOptions.EnableColorFont,
        };

        using CanvasTextLayout layout = new(device, glyph, format, emSize, emSize);
        int requestedPixels = Math.Max(1, (int)MathF.Ceiling(emSize * effectiveScale));
        float alignedDipSize = requestedPixels / effectiveScale;
        float offset = (alignedDipSize - emSize) * 0.5f;

        CanvasImageSource imageSource = new(
            device,
            alignedDipSize,
            alignedDipSize,
            BaseDpi * effectiveScale
        );

        using (
            CanvasDrawingSession session = imageSource.CreateDrawingSession(WinUiColors.Transparent)
        )
        {
            session.TextAntialiasing = CanvasTextAntialiasing.Grayscale;
            session.DrawTextLayout(layout, offset, offset, glyphColor);
        }

        return imageSource;
    }

    private ImageSourceServiceResult RenderOnUiThread(IFontImageSource imageSource, float scale)
    {
        string fontSource = ResolveFontSource(imageSource);
        float emSize = ResolveEmSize(imageSource);
        float effectiveScale = ResolveRenderScale(scale);
        WinUiColor glyphColor = ResolveGlyphColor(imageSource);
        WinUiFontWeight fontWeight = new()
        {
            Weight = (ushort)Math.Clamp((int)imageSource.Font.Weight, 100, 900),
        };
        FontStyle fontStyle = imageSource.Font.Slant switch
        {
            FontSlant.Italic => FontStyle.Italic,
            FontSlant.Oblique => FontStyle.Oblique,
            _ => FontStyle.Normal,
        };

        CanvasDevice device = CanvasDevice.GetSharedDevice();
        if (!ReferenceEquals(_cachedDevice, device))
        {
            _imageCache.Clear();
            _cachedDevice = device;
        }

        string cacheKey = FormattableString.Invariant(
            $"{fontSource}|{imageSource.Glyph}|{emSize:F1}|{fontWeight.Weight}|{(int)fontStyle}|{effectiveScale:F2}|{glyphColor.A:X2}{glyphColor.R:X2}{glyphColor.G:X2}{glyphColor.B:X2}"
        );
        if (_imageCache.TryGetValue(cacheKey, out CanvasImageSource? cached))
        {
            return new ImageSourceServiceResult(cached, resolutionDependent: true, dispose: null);
        }

        CanvasImageSource rendered;
        try
        {
            rendered = RenderWithDevice(
                device,
                imageSource.Glyph,
                fontSource,
                emSize,
                fontWeight,
                fontStyle,
                effectiveScale,
                glyphColor
            );
        }
        catch (COMException ex) when (device.IsDeviceLost(ex.HResult))
        {
            Logger?.LogWarning(
                ex,
                "Win2D graphics device lost while rendering font glyph; retrying with refreshed device. HResult: {HResult}.",
                ex.HResult
            );
            _imageCache.Clear();
            device.RaiseDeviceLost();
            CanvasDevice refreshed = CanvasDevice.GetSharedDevice();
            _cachedDevice = refreshed;
            rendered = RenderWithDevice(
                refreshed,
                imageSource.Glyph,
                fontSource,
                emSize,
                fontWeight,
                fontStyle,
                effectiveScale,
                glyphColor
            );
        }

        if (_imageCache.Count >= MaxCacheEntries)
        {
            _imageCache.Clear();
        }

        _imageCache[cacheKey] = rendered;
        return new ImageSourceServiceResult(rendered, resolutionDependent: true, dispose: null);
    }

    private float ResolveEmSize(IFontImageSource imageSource)
    {
        double resolved = fontManager.GetFontSize(imageSource.Font, DefaultEmSize);
        return double.IsFinite(resolved) && resolved > 0.0 ? (float)resolved : DefaultEmSize;
    }

    private string ResolveFontSource(IFontImageSource imageSource)
    {
        string? family = imageSource.Font.Family;
        return
            !string.IsNullOrEmpty(family)
            && _appFonts.TryGetValue(family, out (string FileName, string FamilyName) appFont)
            ? _fontSourceCache.GetOrAdd(
                family,
                static (_, state) =>
                    ResolveAppFontUri(state.Font.FileName, state.Font.FamilyName)
                    ?? state.Manager.GetFontFamily(state.MauiFont).Source,
                (Font: appFont, Manager: fontManager, MauiFont: imageSource.Font)
            )
            : fontManager.GetFontFamily(imageSource.Font).Source;
    }
}
