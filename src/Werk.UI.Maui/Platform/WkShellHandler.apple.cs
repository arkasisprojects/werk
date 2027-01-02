using System;
using CoreAnimation;
using CoreGraphics;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls.Handlers;
using Microsoft.Maui.Controls.Platform.Compatibility;
using UIKit;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Platform;

/// <summary>
/// Apple-platform <see cref="ShellHandler"/> that renders the Shell flyout over an inset rounded glass or system chrome material backdrop synchronized with <see cref="ThemeResourceDictionary.ActiveThemeChanged"/>.
/// </summary>
public sealed partial class WkShellHandler : ShellHandler
{
    /// <summary>
    /// Creates a custom flyout content renderer backed by a rounded <c>UIGlassEffect</c> on OS 26+ or <c>UIBlurEffectStyle.SystemChromeMaterial</c> on earlier versions.
    /// </summary>
    /// <returns>The platform flyout content renderer for this handler.</returns>
    protected override IShellFlyoutContentRenderer CreateShellFlyoutContentRenderer()
    {
        return new WkShellFlyoutContentRenderer(this);
    }
}

file sealed partial class WkShellFlyoutContentRenderer(IShellContext context)
    : ShellFlyoutContentRenderer(context)
{
    private const double GlassInset = Spacings.Space100;
    private const float GlassCornerRadius = 24f;

    private UIVisualEffectView? _glassBackgroundView;
    private UITableView? _flyoutTableView;
    private bool _subscribedToTheme;

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();

        if (View is null)
        {
            return;
        }

        View.BackgroundColor = UIColor.Clear;

        UIVisualEffect effect =
            OperatingSystem.IsIOSVersionAtLeast(26)
            || OperatingSystem.IsMacCatalystVersionAtLeast(26)
                ? UIGlassEffect.Create(UIGlassEffectStyle.Regular)
                : UIBlurEffect.FromStyle(UIBlurEffectStyle.SystemChromeMaterial);

        UIVisualEffectView glassView = new(effect)
        {
            UserInteractionEnabled = false,
            ClipsToBounds = true,
        };
        glassView.Layer.CornerRadius = GlassCornerRadius;
        glassView.Layer.CornerCurve = CACornerCurve.Continuous;

        _glassBackgroundView = glassView;
        View.InsertSubview(glassView, 0);
        ApplyInterfaceStyle(ResolveActiveTheme());
        ClearFlyoutTableBackground();

        if (!_subscribedToTheme)
        {
            _subscribedToTheme = true;
            ThemeResourceDictionary.ActiveThemeChanged += OnActiveThemeChanged;
        }
    }

    public override void ViewDidLayoutSubviews()
    {
        base.ViewDidLayoutSubviews();

        if (View is null || _glassBackgroundView is null)
        {
            return;
        }

        CGRect bounds = View.Bounds;
        UIEdgeInsets safeArea = View.SafeAreaInsets;
        double leftInset = Math.Max((double)safeArea.Left, GlassInset);
        double rightInset = Math.Max((double)safeArea.Right, GlassInset);
        double topInset = Math.Max((double)safeArea.Top, GlassInset);
        double bottomInset = Math.Max((double)safeArea.Bottom, GlassInset);
        double width = Math.Max((double)bounds.Width - leftInset - rightInset, 0.0);
        double height = Math.Max((double)bounds.Height - topInset - bottomInset, 0.0);

        CGRect targetFrame = new(leftInset, topInset, width, height);
        if (_glassBackgroundView.Frame != targetFrame)
        {
            _glassBackgroundView.Frame = targetFrame;
        }

        if (_flyoutTableView is not null)
        {
            _flyoutTableView.ClipsToBounds = true;
            _flyoutTableView.Layer.CornerRadius = GlassCornerRadius;
        }

        if (View.Subviews.Length > 0 && !ReferenceEquals(View.Subviews[0], _glassBackgroundView))
        {
            View.SendSubviewToBack(_glassBackgroundView);
        }

        ClearFlyoutTableBackground();
    }

    protected override ShellTableViewController CreateShellTableViewController()
    {
        ShellTableViewController controller = base.CreateShellTableViewController();
        _flyoutTableView = controller.TableView;
        ClearFlyoutTableBackground();
        return controller;
    }

    protected override void UpdateBackground()
    {
        base.UpdateBackground();

        if (View is not null)
        {
            View.BackgroundColor = UIColor.Clear;
            ClearFlyoutTableBackground();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_subscribedToTheme)
            {
                _subscribedToTheme = false;
                ThemeResourceDictionary.ActiveThemeChanged -= OnActiveThemeChanged;
            }

            _glassBackgroundView?.RemoveFromSuperview();
            _glassBackgroundView?.Dispose();
            _glassBackgroundView = null;
            _flyoutTableView = null;
        }

        base.Dispose(disposing);
    }

    private static AppTheme ResolveActiveTheme()
    {
        return Microsoft.Maui.Controls.Application.Current is not { } app ? AppTheme.Light
            : app.UserAppTheme != AppTheme.Unspecified ? app.UserAppTheme
            : app.RequestedTheme;
    }

    private void OnActiveThemeChanged(object? sender, AppTheme theme)
    {
        ApplyInterfaceStyle(theme);
    }

    private void ApplyInterfaceStyle(AppTheme theme)
    {
        View?.OverrideUserInterfaceStyle =
            theme == AppTheme.Dark ? UIUserInterfaceStyle.Dark : UIUserInterfaceStyle.Light;
    }

    private void ClearFlyoutTableBackground()
    {
        if (_flyoutTableView is not null)
        {
            _flyoutTableView.BackgroundColor = UIColor.Clear;
            _flyoutTableView.BackgroundView = null;
        }
    }
}
