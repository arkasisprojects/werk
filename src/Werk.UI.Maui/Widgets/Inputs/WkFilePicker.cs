using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Storage;
using Syncfusion.Maui.Toolkit.EffectsView;
using Werk.UI.Maui.Theme;
using Werk.UI.Maui.Widgets.Buttons;
using Werk.UI.Maui.Widgets.Layout;
using Werk.UI.Maui.Widgets.Primitives;
using Werk.UI.Maui.Widgets.Typography;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// File picker and attachment list combining a dashed dropzone (backed by <see cref="FilePicker"/> or a custom <see cref="PickCommand"/>) with a card-framed list of <see cref="WkAttachmentItem"/> rows.
/// Supports multi-file limits, thumbnails, per-item removal, read-only viewing, and validation messaging.
/// </summary>
public sealed partial class WkFilePicker : ContentView
{
    private const double DropzoneMinHeight = 76.0;
    private const double ThumbnailSize = 36.0;
    private const double DashLength = 6.0;
    private const double DashGap = 4.0;

    private readonly Grid _headerRow;
    private readonly WkLabel _headerLabel;
    private readonly WkLabel _countLabel;
    private readonly Border _dropzoneBorder;
    private readonly SfEffectsView _dropzoneEffects;
    private readonly WkIcon _dropzoneIcon;
    private readonly WkLabel _dropzoneTitle;
    private readonly WkLabel _dropzoneHint;
    private readonly WkCard _listCard;
    private readonly VerticalStackLayout _listStack;
    private readonly WkLabel _assistiveLabel;
    private readonly WkCollectionSubscription _itemsSubscription;
    private readonly WkPointerState _dropzonePointer;
    private bool _isDragOver;
    private bool _isPicking;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkFilePicker"/> class.
    /// </summary>
    public WkFilePicker()
    {
        VerticalStackLayout dropzoneContent = new()
        {
            Spacing = Spacings.Space50,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Padding = new Thickness(Spacings.Space200, Spacings.Space150),
            Children =
            {
                new HorizontalStackLayout
                {
                    Spacing = Spacings.Space100,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new WkIcon
                        {
                            Glyph = MaterialGlyphs.UploadFile,
                            Size = WkSize.Medium,
                            Tone = WkTone.Primary,
                        }
                            .CenterVertical()
                            .Assign(out _dropzoneIcon),
                        new WkLabel
                        {
                            Text = Placeholder ?? WkUIStrings.Current.FilePickerPlaceholder,
                            Variant = WkLabelVariant.LabelLarge,
                        }
                            .CenterVertical()
                            .Assign(out _dropzoneTitle),
                    },
                },
                new WkLabel
                {
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                    HorizontalTextAlignment = TextAlignment.Center,
                }
                    .IsVisible(false)
                    .Assign(out _dropzoneHint),
            },
        };

        _dropzoneEffects = WkToneResources.CreateEffectsView(dropzoneContent);
        _dropzoneEffects.TouchUp += OnDropzoneTapped;

        _dropzoneBorder = new Border
        {
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(CornerRadii.Medium),
            },
            StrokeDashArray = [DashLength, DashGap],
            MinimumHeightRequest = DropzoneMinHeight,
            Padding = Thickness.Zero,
            Content = _dropzoneEffects,
        };

        DropGestureRecognizer dropGesture = new() { AllowDrop = true };
        dropGesture.DragOver += (_, _) =>
        {
            if (IsEnabled && !IsReadOnly && !IsAtMaxFiles())
            {
                _isDragOver = true;
                UpdateDropzoneVisuals();
            }
        };
        dropGesture.DragLeave += (_, _) =>
        {
            _isDragOver = false;
            UpdateDropzoneVisuals();
        };
        dropGesture.Drop += (_, _) =>
        {
            _isDragOver = false;
            UpdateDropzoneVisuals();
        };
        _dropzoneBorder.GestureRecognizers.Add(dropGesture);

        _listStack = new VerticalStackLayout { Spacing = 0.0 };
        _listCard = new WkCard
        {
            Variant = WkCardVariant.Outlined,
            IsVisible = false,
            Content = _listStack,
        }.Padding(0);

        Content = new VerticalStackLayout
        {
            Spacing = Spacings.Space75,
            Children =
            {
                new Grid
                {
                    ColumnSpacing = Spacings.Space100,
                    ColumnDefinitions = GridRowsColumns.Columns.Define(
                        GridLength.Star,
                        GridLength.Auto
                    ),
                    Children =
                    {
                        new WkLabel { Variant = WkLabelVariant.LabelLarge }
                            .CenterVertical()
                            .IsVisible(false)
                            .Assign(out _headerLabel)
                            .Column(0),
                        new WkLabel { Variant = WkLabelVariant.LabelSmall, Tone = WkTone.Muted }
                            .CenterVertical()
                            .IsVisible(false)
                            .Assign(out _countLabel)
                            .Column(1),
                    },
                }.Assign(out _headerRow),
                _dropzoneBorder,
                _listCard,
                new WkLabel { Variant = WkLabelVariant.BodySmall }
                    .Margins(left: Spacings.Space50)
                    .IsVisible(false)
                    .Assign(out _assistiveLabel),
            },
        };

        _dropzonePointer = new(_dropzoneBorder, UpdateDropzoneVisuals);
        _itemsSubscription = new(this, RebuildItems);
        Unloaded += (_, _) => ResetDragOver();
        HandlerChanging += (_, e) =>
        {
            if (e.NewHandler is null)
            {
                ResetDragOver();
            }
        };

        WkAccessibility.SetDecorative(_dropzoneIcon);
        WkAccessibility.SetDecorative(_dropzoneTitle);
        WkAccessibility.SetDecorative(_dropzoneHint);

        UpdateHeaderAndCount();
        UpdateDropzoneVisuals();
        UpdateSupportingText();
        RebuildItems();
        UpdateAccessibility();
    }

    /// <summary>
    /// Occurs when <see cref="Items"/> changes.
    /// </summary>
    public event EventHandler<IReadOnlyList<WkAttachmentItem>>? ItemsChanged;

    /// <summary>
    /// Occurs when the built-in platform file picker appends one or more attachments to <see cref="Items"/>.
    /// </summary>
    public event EventHandler<IReadOnlyList<WkAttachmentItem>>? FilesAdded;

    /// <summary>
    /// Occurs when the user taps an attachment row while the control is enabled.
    /// </summary>
    public event EventHandler<WkAttachmentItem>? ItemTapped;

    /// <summary>
    /// Occurs when the user removes an attachment row from <see cref="Items"/>.
    /// </summary>
    public event EventHandler<WkAttachmentItem>? ItemRemoved;

    /// <summary>
    /// Gets or sets the header label displayed above the dropzone.
    /// </summary>
    [BindableProperty]
    public partial string? Label { get; set; }

    /// <summary>
    /// Gets or sets the primary prompt text shown inside the dropzone.
    /// </summary>
    /// <remarks>
    /// Falls back to the localized default file picker placeholder when <see langword="null"/>.
    /// </remarks>
    [BindableProperty]
    public partial string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets optional secondary hint text displayed below <see cref="Placeholder"/> inside the dropzone.
    /// </summary>
    [BindableProperty]
    public partial string? SupportingHint { get; set; }

    /// <summary>
    /// Gets or sets the title passed to the platform file picker dialog.
    /// </summary>
    /// <remarks>
    /// Falls back to <see cref="Label"/> when <see langword="null"/> or whitespace.
    /// </remarks>
    [BindableProperty]
    public partial string? PickerTitle { get; set; }

    /// <summary>
    /// Gets or sets the list of attached <see cref="WkAttachmentItem"/> entries.
    /// </summary>
    /// <remarks>
    /// Uses two-way binding by default. Adding or removing items through the UI replaces this property with a new read-only list.
    /// </remarks>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial IReadOnlyList<WkAttachmentItem>? Items { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the platform file picker allows selecting multiple files at once. Defaults to <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial bool AllowMultiple { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum number of attachments allowed.
    /// </summary>
    /// <remarks>
    /// Values less than or equal to <c>0</c> impose no limit. When the limit is reached, the dropzone is hidden.
    /// </remarks>
    [BindableProperty]
    public partial int MaxFiles { get; set; }

    /// <summary>
    /// Gets or sets optional platform file-type filters passed to the built-in <see cref="FilePicker"/>.
    /// </summary>
    [BindableProperty]
    public partial FilePickerFileType? FileTypes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the picker hides the dropzone and disables attachment removal while keeping items viewable.
    /// </summary>
    [BindableProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets optional helper text displayed beneath the picker when <see cref="HasError"/> is <see langword="false"/>.
    /// </summary>
    [BindableProperty]
    public partial string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets validation error text displayed beneath the picker when <see cref="HasError"/> is <see langword="true"/>.
    /// </summary>
    [BindableProperty]
    public partial string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the dropzone and supporting text display an error state.
    /// </summary>
    [BindableProperty]
    public partial bool HasError { get; set; }

    /// <summary>
    /// Gets or sets an optional command executed instead of opening the platform <see cref="FilePicker"/> when the dropzone is tapped.
    /// </summary>
    [BindableProperty]
    public partial ICommand? PickCommand { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="PickCommand"/> when executed.
    /// </summary>
    [BindableProperty]
    public partial object? PickCommandParameter { get; set; }

    /// <summary>
    /// Gets or sets an optional command executed with the tapped <see cref="WkAttachmentItem"/> before <see cref="ItemTapped"/> is raised.
    /// </summary>
    [BindableProperty]
    public partial ICommand? ItemCommand { get; set; }

    /// <summary>
    /// Gets or sets an optional command executed with the removed <see cref="WkAttachmentItem"/> before <see cref="ItemRemoved"/> is raised.
    /// </summary>
    [BindableProperty]
    public partial ICommand? RemoveCommand { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(Label):
                _headerLabel.Text = Label ?? string.Empty;
                _headerLabel.IsVisible = !string.IsNullOrWhiteSpace(Label);
                UpdateHeaderAndCount();
                UpdateAccessibility();
                break;
            case nameof(Placeholder):
                _dropzoneTitle.Text = Placeholder ?? WkUIStrings.Current.FilePickerPlaceholder;
                UpdateAccessibility();
                break;
            case nameof(SupportingHint):
                _dropzoneHint.Text = SupportingHint ?? string.Empty;
                _dropzoneHint.IsVisible = !string.IsNullOrWhiteSpace(SupportingHint);
                break;
            case nameof(Items):
                _itemsSubscription.Set(Items);
                RebuildItems();
                ItemsChanged?.Invoke(this, Items ?? []);
                break;
            case nameof(MaxFiles):
                UpdateHeaderAndCount();
                UpdateDropzoneVisuals();
                break;
            case nameof(IsReadOnly):
                if (IsReadOnly)
                {
                    _isDragOver = false;
                    _dropzonePointer.Reset();
                }

                UpdateDropzoneVisuals();
                RebuildItems();
                break;
            case nameof(HelperText):
            case nameof(ErrorText):
            case nameof(HasError):
                UpdateSupportingText();
                UpdateDropzoneVisuals();
                UpdateAccessibility();
                break;
            case nameof(IsEnabled):
                _headerLabel.IsEnabled = IsEnabled;
                _countLabel.IsEnabled = IsEnabled;
                _listCard.IsEnabled = IsEnabled;
                _assistiveLabel.IsEnabled = IsEnabled;
                if (!IsEnabled)
                {
                    _isDragOver = false;
                    _dropzonePointer.Reset();
                }

                UpdateDropzoneVisuals();
                RebuildItems();
                UpdateAccessibility();
                break;
            default:
                if (WkAccessibility.IsSemanticProperty(propertyName))
                {
                    UpdateAccessibility();
                }

                break;
        }
    }

    private static WkAttachmentItem MapFileResult(FileResult result)
    {
        long? sizeBytes = null;
        if (!string.IsNullOrWhiteSpace(result.FullPath))
        {
            try
            {
                FileInfo info = new(result.FullPath);
                if (info.Exists)
                {
                    sizeBytes = info.Length;
                }
            }
            catch (Exception ex) when (WkToneResources.IsNonCriticalException(ex))
            {
                sizeBytes = null;
            }
        }

        return new WkAttachmentItem
        {
            FileName = result.FileName,
            SizeBytes = sizeBytes,
            ContentType = result.ContentType,
            FullPath = result.FullPath,
        };
    }

    private bool IsAtMaxFiles()
    {
        return MaxFiles > 0 && (Items?.Count ?? 0) >= MaxFiles;
    }

    private void OnDropzoneTapped(object? sender, EventArgs e)
    {
        if (!IsEnabled || IsReadOnly || IsAtMaxFiles())
        {
            return;
        }

        if (PickCommand is not null)
        {
            PickCommand.TryExecute(PickCommandParameter);
            return;
        }

        _ = PickFromPlatformAsync();
    }

    private async Task PickFromPlatformAsync()
    {
        if (_isPicking)
        {
            return;
        }

        _isPicking = true;
        try
        {
            PickOptions options = new()
            {
                PickerTitle = string.IsNullOrWhiteSpace(PickerTitle) ? Label : PickerTitle,
                FileTypes = FileTypes,
            };

            List<FileResult> picked = [];
            if (AllowMultiple)
            {
                IEnumerable<FileResult>? results = await FilePicker.Default.PickMultipleAsync(
                    options
                );
                if (results is not null)
                {
                    picked.AddRange(results);
                }
            }
            else
            {
                FileResult? single = await FilePicker.Default.PickAsync(options);
                if (single is not null)
                {
                    picked.Add(single);
                }
            }

            if (picked.Count == 0 || !IsEnabled || IsReadOnly)
            {
                return;
            }

            List<WkAttachmentItem> nextItems = Items is not null ? [.. Items] : [];
            List<WkAttachmentItem> added = [];
            foreach (FileResult result in picked)
            {
                if (MaxFiles > 0 && nextItems.Count >= MaxFiles)
                {
                    break;
                }

                WkAttachmentItem item = MapFileResult(result);
                nextItems.Add(item);
                added.Add(item);
            }

            if (added.Count == 0)
            {
                return;
            }

            Items = nextItems.AsReadOnly();
            FilesAdded?.Invoke(this, added.AsReadOnly());
        }
        catch (Exception ex) when (WkToneResources.IsNonCriticalException(ex)) { }
        finally
        {
            _isPicking = false;
        }
    }

    private void RebuildItems()
    {
        _listStack.Children.Clear();
        UpdateHeaderAndCount();
        UpdateDropzoneVisuals();

        if (Items is not { Count: > 0 } items)
        {
            _listCard.IsVisible = false;
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is not { } item)
            {
                continue;
            }

            if (_listStack.Children.Count > 0)
            {
                _listStack.Children.Add(new WkDivider());
            }

            _listStack.Children.Add(BuildAttachmentRow(item));
        }

        _listCard.IsVisible = _listStack.Children.Count > 0;
    }

    private View BuildAttachmentRow(WkAttachmentItem item)
    {
        View leading;
        if (item.Thumbnail is not null)
        {
            leading = new Border
            {
                WidthRequest = ThumbnailSize,
                HeightRequest = ThumbnailSize,
                StrokeThickness = ControlSizes.StrokeNone,
                Stroke = Brush.Transparent,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
                Padding = Thickness.Zero,
                Content = new Image { Source = item.Thumbnail, Aspect = Aspect.AspectFill },
            };
        }
        else
        {
            Border badgeBg = new()
            {
                StrokeThickness = ControlSizes.StrokeNone,
                Stroke = Brush.Transparent,
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(CornerRadii.Small),
                },
            };
            WkToneResources.SetDynamicBackground(
                badgeBg,
                IsEnabled ? ColorKeys.PrimaryContainer : ColorKeys.OnSurfaceDisabledContainer
            );
            WkIcon typeIcon = new()
            {
                Glyph = item.ResolveGlyph(),
                Size = WkSize.Small,
                CustomColorKey = IsEnabled
                    ? ColorKeys.OnPrimaryContainer
                    : ColorKeys.OnSurfaceDisabled,
                InputTransparent = true,
            };
            leading = new Grid
            {
                WidthRequest = ThumbnailSize,
                HeightRequest = ThumbnailSize,
                Children = { badgeBg, typeIcon.Center() },
            };
        }

        string? metadata = item.FormatMetadata();
        VerticalStackLayout textStack = new()
        {
            Spacing = Spacings.Space25,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new WkLabel
                {
                    Text = item.FileName,
                    Variant = WkLabelVariant.BodyMedium,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.MiddleTruncation,
                    IsEnabled = IsEnabled,
                },
            },
        };
        if (metadata is not null)
        {
            textStack.Children.Add(
                new WkLabel
                {
                    Text = metadata,
                    Variant = WkLabelVariant.LabelSmall,
                    Tone = WkTone.Muted,
                    MaxLines = 1,
                    IsEnabled = IsEnabled,
                }
            );
        }

        Grid rowContent = new()
        {
            ColumnSpacing = Spacings.Space150,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Auto, GridLength.Star),
            Padding = new Thickness(Spacings.Space150, Spacings.Space100),
            Children = { leading.CenterVertical().Column(0), textStack.Column(1) },
        };

        SfEffectsView rowEffects = WkToneResources.CreateEffectsView(
            rowContent,
            isInteractive: IsEnabled
        );
        rowEffects.TouchUp += (_, _) =>
        {
            if (!IsEnabled)
            {
                return;
            }

            ItemCommand.TryExecute(item);

            ItemTapped?.Invoke(this, item);
        };
        WkAccessibility.SetSemantics(rowEffects, item.FileName);

        if (!item.IsRemovable || IsReadOnly || !IsEnabled)
        {
            _ = WkPointerState.AttachHoverBackground(rowEffects, () => IsEnabled);
            return rowEffects;
        }

        WkIconButton removeButton = new()
        {
            Glyph = MaterialGlyphs.Close,
            Size = WkSize.Small,
            Variant = WkIconButtonVariant.Standard,
            Tone = WkTone.Muted,
        };
        SemanticProperties.SetDescription(
            removeButton,
            WkUIStrings.Format(WkUIStrings.Current.RemoveItemFormat, item.FileName)
        );
        removeButton.Clicked += (_, _) => RemoveAttachment(item);

        Grid rowHost = new()
        {
            ColumnSpacing = 0.0,
            ColumnDefinitions = GridRowsColumns.Columns.Define(GridLength.Star, GridLength.Auto),
            Children =
            {
                rowEffects.Column(0),
                removeButton.CenterVertical().Margins(right: Spacings.Space75).Column(1),
            },
        };
        _ = WkPointerState.AttachHoverBackground(rowHost, () => IsEnabled);
        return rowHost;
    }

    private void RemoveAttachment(WkAttachmentItem item)
    {
        if (!IsEnabled || IsReadOnly || Items is not { Count: > 0 } current)
        {
            return;
        }

        List<WkAttachmentItem> next = [.. current];
        if (!next.Remove(item))
        {
            return;
        }

        Items = next.AsReadOnly();
        RemoveCommand.TryExecute(item);

        ItemRemoved?.Invoke(this, item);
    }

    private void UpdateHeaderAndCount()
    {
        if (MaxFiles > 0)
        {
            _countLabel.Text = $"{Items?.Count ?? 0} / {MaxFiles}";
            _countLabel.IsVisible = true;
        }
        else
        {
            _countLabel.Text = string.Empty;
            _countLabel.IsVisible = false;
        }

        _headerRow.IsVisible = _headerLabel.IsVisible || _countLabel.IsVisible;
    }

    private void ResetDragOver()
    {
        if (!_isDragOver)
        {
            return;
        }

        _isDragOver = false;
        UpdateDropzoneVisuals();
    }

    private void UpdateDropzoneVisuals()
    {
        bool showDropzone = !IsReadOnly && !IsAtMaxFiles();
        _dropzoneBorder.IsVisible = showDropzone;
        WkToneResources.SetInteractive(_dropzoneEffects, IsEnabled && showDropzone);

        _dropzoneIcon.IsEnabled = IsEnabled;
        _dropzoneTitle.IsEnabled = IsEnabled;
        _dropzoneHint.IsEnabled = IsEnabled;

        if (!IsEnabled)
        {
            WkToneResources.SetDynamicBackground(
                _dropzoneBorder,
                ColorKeys.OnSurfaceDisabledSubtle
            );
            WkToneResources.SetDynamicStroke(_dropzoneBorder, ColorKeys.OutlineDisabled);
            _dropzoneIcon.Tone = WkTone.Muted;
            return;
        }

        if (_isDragOver)
        {
            WkToneResources.SetDynamicBackground(_dropzoneBorder, ColorKeys.PrimaryContainer);
            WkToneResources.SetDynamicStroke(
                _dropzoneBorder,
                ColorKeys.Primary,
                ControlSizes.StrokeMedium
            );
            _dropzoneIcon.Tone = WkTone.Primary;
            return;
        }

        WkToneResources.SetDynamicBackground(
            _dropzoneBorder,
            _dropzonePointer.IsHovered
                ? ColorKeys.SurfaceContainerLow
                : ColorKeys.SurfaceContainerLowest
        );
        WkToneResources.SetDynamicStroke(
            _dropzoneBorder,
            HasError ? ColorKeys.Error
                : _dropzonePointer.IsHovered ? ColorKeys.Primary
                : ColorKeys.Outline
        );
        _dropzoneIcon.Tone = HasError ? WkTone.Error : WkTone.Primary;
    }

    private void UpdateSupportingText()
    {
        WkFieldChrome.ApplySupportingText(_assistiveLabel, HasError, ErrorText, HelperText);
    }

    private void UpdateAccessibility()
    {
        WkAccessibility.ForwardSemantics(
            this,
            _dropzoneEffects,
            fallbackDescription: WkAccessibility.JoinParts(
                Label,
                Placeholder ?? WkUIStrings.Current.FilePickerPlaceholder
            ),
            fallbackHint: HasError ? ErrorText : HelperText
        );
    }
}
