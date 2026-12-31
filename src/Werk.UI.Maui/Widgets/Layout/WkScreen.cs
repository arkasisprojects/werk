using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Layout;

/// <summary>
/// Page-level body layout providing optional scrolling, responsive max-width clamping, vertical centering, and tokenized outer padding.
/// Commonly hosts <see cref="WkCard"/>, <see cref="WkSection"/>, or <see cref="Feedback.WkStateView{TData}"/>.
/// </summary>
public sealed partial class WkScreen : ContentView
{
    private readonly ScrollView _scrollView;
    private readonly Grid _outerGrid;
    private readonly MaxWidthHost _bodyHost;
    private bool _hasExplicitPadding;
    private bool _applyingResponsivePadding;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkScreen"/> class with scrolling and responsive outer padding enabled.
    /// </summary>
    public WkScreen()
    {
        Content = new ScrollView
        {
            Content = new Grid { Children = { new MaxWidthHost().Fill().Assign(out _bodyHost) } }
                .Fill()
                .Assign(out _outerGrid),
        }.Assign(out _scrollView);

        ApplyResponsivePadding();
        SizeChanged += (_, _) => ApplyResponsivePadding();
        ApplyLayoutOptions();
    }

    /// <summary>
    /// Gets or sets the main content hosted inside the screen body.
    /// </summary>
    [BindableProperty]
    public partial View? BodyContent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="BodyContent"/> is wrapped in a <see cref="ScrollView"/>.
    /// </summary>
    /// <remarks>Defaults to <see langword="true"/>.</remarks>
    [BindableProperty]
    public partial bool IsScrollable { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum width, in device-independent units, applied to <see cref="BodyContent"/>.
    /// </summary>
    /// <remarks>Defaults to <see cref="double.PositiveInfinity"/> (unconstrained). Non-finite values or values less than or equal to zero are treated as unconstrained.</remarks>
    [BindableProperty]
    public partial double MaxContentWidth { get; set; } = double.PositiveInfinity;

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="BodyContent"/> is centered vertically within the available space.
    /// </summary>
    [BindableProperty]
    public partial bool CenterVertically { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether outer padding automatically tracks <see cref="WkBreakpoints.ResolveMargin(WkBreakpoint)"/> on width changes.
    /// </summary>
    /// <remarks>Defaults to <see langword="true"/>. Once <see cref="ContentPadding"/> is set explicitly, automatic updates stop permanently.</remarks>
    [BindableProperty]
    public partial bool UseResponsivePadding { get; set; } = true;

    /// <summary>
    /// Gets or sets the outer padding around <see cref="BodyContent"/>.
    /// </summary>
    /// <remarks>Initially derived from <see cref="WkBreakpoints.ResolveMargin(WkBreakpoint)"/> while <see cref="UseResponsivePadding"/> is <see langword="true"/>. Setting this property explicitly locks the value and disables further automatic updates.</remarks>
    [BindableProperty]
    public partial Thickness ContentPadding { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(BodyContent):
                _bodyHost.Content = BodyContent;
                break;
            case nameof(ContentPadding):
                if (!_applyingResponsivePadding)
                {
                    _hasExplicitPadding = true;
                }

                ApplyLayoutOptions();
                break;
            case nameof(UseResponsivePadding):
                ApplyResponsivePadding();
                ApplyLayoutOptions();
                break;
            case nameof(IsScrollable):
            case nameof(MaxContentWidth):
            case nameof(CenterVertically):
                ApplyLayoutOptions();
                break;
        }
    }

    private void ApplyResponsivePadding()
    {
        if (!UseResponsivePadding || _hasExplicitPadding)
        {
            return;
        }

        double margin =
            Width > 0.0
                ? WkBreakpoints.ResolveMargin(WkBreakpoints.Resolve(Width))
                : WkBreakpoints.CompactMargin;
        Thickness target = new(margin);
        if (ContentPadding == target)
        {
            return;
        }

        _applyingResponsivePadding = true;
        try
        {
            ContentPadding = target;
        }
        finally
        {
            _applyingResponsivePadding = false;
        }
    }

    private void ApplyLayoutOptions()
    {
        _outerGrid.Padding = ContentPadding;
        _outerGrid.HorizontalOptions = LayoutOptions.Fill;
        _outerGrid.VerticalOptions = LayoutOptions.Fill;
        _bodyHost.MaxContentWidth =
            double.IsFinite(MaxContentWidth) && MaxContentWidth > 0.0
                ? MaxContentWidth
                : double.PositiveInfinity;
        _bodyHost.HorizontalOptions = LayoutOptions.Fill;
        _bodyHost.VerticalOptions = CenterVertically ? LayoutOptions.Center : LayoutOptions.Fill;
        _bodyHost.InvalidateMeasure();

        if (IsScrollable)
        {
            if (!ReferenceEquals(Content, _scrollView))
            {
                Content = null;
                _scrollView.Content = _outerGrid;
                Content = _scrollView;
            }
        }
        else if (!ReferenceEquals(Content, _outerGrid))
        {
            _scrollView.Content = null;
            Content = _outerGrid;
        }
    }
}
