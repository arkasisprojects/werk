using System;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using Microsoft.Maui.Controls;
using Werk.Primitives.Functional;
using Werk.UI.Maui.Widgets.Primitives;

namespace Werk.UI.Maui.Widgets.Feedback;

/// <summary>
/// Declarative view switcher that renders loading, error, or data content based on a bound <see cref="State{TData}"/>.
/// Commonly paired with <see cref="WkShimmer"/> or <see cref="WkProgressIndicator"/> for loading and <see cref="WkEmptyState"/> or <see cref="WkBanner"/> for errors.
/// </summary>
/// <typeparam name="TData">Type of the loaded payload rendered in the data state.</typeparam>
public sealed partial class WkStateView<TData> : ContentView
{
    private readonly ContentView _dataContentViewContainer;
    private readonly ContentView _loadingViewContainer;
    private readonly ContentView _errorViewContainer;

    private DataTemplate? _appliedDataTemplate;
    private DataTemplate? _appliedLoadingTemplate;
    private DataTemplate? _appliedErrorTemplate;
    private WkProgressIndicator? _defaultLoadingIndicator;

    /// <summary>
    /// Initializes a new instance of the <see cref="WkStateView{TData}"/> class.
    /// </summary>
    public WkStateView()
    {
        Content = new Grid
        {
            Children =
            {
                new ContentView().IsVisible(false).Assign(out _dataContentViewContainer),
                new ContentView().IsVisible(true).Assign(out _loadingViewContainer),
                new ContentView().IsVisible(false).Assign(out _errorViewContainer),
            },
        };

        Loaded += OnStateViewLoaded;
        Unloaded += OnStateViewUnloaded;
        UpdateState(State);
    }

    /// <summary>
    /// Gets or sets the state driving which content container is displayed.
    /// </summary>
    /// <remarks>
    /// Renders the loading container for <see cref="Progress"/>, the error container for <see cref="Exception"/>, and the data container for <typeparamref name="TData"/>. Any other value hides all three containers and clears the data container.
    /// </remarks>
    [BindableProperty]
    public partial State<TData> State { get; set; }

    /// <summary>
    /// Gets or sets the static view displayed in the data state when <see cref="DataTemplate"/> is unset or produces no view.
    /// </summary>
    [BindableProperty]
    public partial View? DataContent { get; set; }

    /// <summary>
    /// Gets or sets the template or <see cref="DataTemplateSelector"/> instantiated for the data state.
    /// </summary>
    /// <remarks>
    /// Takes precedence over <see cref="DataContent"/>. When the resolved template reference is unchanged, the existing view is reused and its <see cref="BindableObject.BindingContext"/> is updated to the new payload.
    /// </remarks>
    [BindableProperty]
    public partial DataTemplate? DataTemplate { get; set; }

    /// <summary>
    /// Gets or sets the static view displayed in the loading state when <see cref="LoadingTemplate"/> is unset or produces no view.
    /// </summary>
    /// <remarks>
    /// When both this property and the resolved <see cref="LoadingTemplate"/> are null, displays a default centered <see cref="WkProgressIndicator"/> that reflects <see cref="Progress.Ratio"/> or <see cref="Progress.Steps"/> percentages when available.
    /// </remarks>
    [BindableProperty]
    public partial View? LoadingContent { get; set; }

    /// <summary>
    /// Gets or sets the template or <see cref="DataTemplateSelector"/> instantiated for the loading state.
    /// </summary>
    /// <remarks>
    /// Takes precedence over <see cref="LoadingContent"/>. When the resolved template reference is unchanged, the existing view is reused and its <see cref="BindableObject.BindingContext"/> is updated to the new <see cref="Progress"/> value.
    /// </remarks>
    [BindableProperty]
    public partial DataTemplate? LoadingTemplate { get; set; }

    /// <summary>
    /// Gets or sets the static view displayed in the error state when <see cref="ErrorTemplate"/> is unset or produces no view.
    /// </summary>
    [BindableProperty]
    public partial View? ErrorContent { get; set; }

    /// <summary>
    /// Gets or sets the template or <see cref="DataTemplateSelector"/> instantiated for the error state.
    /// </summary>
    /// <remarks>
    /// Takes precedence over <see cref="ErrorContent"/>. When the resolved template reference is unchanged, the existing view is reused and its <see cref="BindableObject.BindingContext"/> is updated to the new <see cref="Exception"/> instance.
    /// </remarks>
    [BindableProperty]
    public partial DataTemplate? ErrorTemplate { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(State):
                UpdateState(State);
                break;
            case nameof(DataContent):
                if (_appliedDataTemplate is null)
                {
                    ResetContainer(
                        _dataContentViewContainer,
                        ref _appliedDataTemplate,
                        State.HasData
                    );
                }

                break;
            case nameof(DataTemplate):
                ResetContainer(_dataContentViewContainer, ref _appliedDataTemplate, State.HasData);
                break;
            case nameof(LoadingContent):
                if (_appliedLoadingTemplate is null)
                {
                    ResetContainer(
                        _loadingViewContainer,
                        ref _appliedLoadingTemplate,
                        State.IsLoading
                    );
                }

                break;
            case nameof(LoadingTemplate):
                ResetContainer(_loadingViewContainer, ref _appliedLoadingTemplate, State.IsLoading);
                break;
            case nameof(ErrorContent):
                if (_appliedErrorTemplate is null)
                {
                    ResetContainer(_errorViewContainer, ref _appliedErrorTemplate, State.HasError);
                }

                break;
            case nameof(ErrorTemplate):
                ResetContainer(_errorViewContainer, ref _appliedErrorTemplate, State.HasError);
                break;
        }
    }

    private void OnStateViewLoaded(object? sender, EventArgs e)
    {
        if (State is Progress progress)
        {
            ShowLoading(progress);
        }
    }

    private void OnStateViewUnloaded(object? sender, EventArgs e)
    {
        StopDefaultLoadingAnimation();
    }

    private void ResetContainer(
        ContentView container,
        ref DataTemplate? appliedTemplate,
        bool shouldRefresh
    )
    {
        container.Content = null;
        appliedTemplate = null;

        if (shouldRefresh)
        {
            UpdateState(State);
        }
    }

    private void UpdateState(State<TData> state)
    {
        switch (state)
        {
            case Progress progress:
                ShowLoading(progress);
                break;
            case Exception error:
                ShowError(error);
                break;
            case TData data:
                ShowContent(data);
                break;
            default:
                StopDefaultLoadingAnimation();
                _loadingViewContainer.IsVisible = false;
                _errorViewContainer.IsVisible = false;
                _dataContentViewContainer.IsVisible = false;
                _dataContentViewContainer.Content = null;
                _appliedDataTemplate = null;
                break;
        }
    }

    private void ShowContent(TData? data)
    {
        StopDefaultLoadingAnimation();
        _loadingViewContainer.IsVisible = false;
        _errorViewContainer.IsVisible = false;
        _dataContentViewContainer.IsVisible = true;

        ApplyContainerContent(
            _dataContentViewContainer,
            DataTemplate,
            DataContent,
            data,
            ref _appliedDataTemplate
        );
    }

    private void ShowLoading(Progress progress)
    {
        _dataContentViewContainer.IsVisible = false;
        _errorViewContainer.IsVisible = false;
        _loadingViewContainer.IsVisible = true;

        DataTemplate? resolvedTemplate = LoadingTemplate is DataTemplateSelector selector
            ? selector.SelectTemplate(progress, this)
            : LoadingTemplate;

        if (resolvedTemplate is null && LoadingContent is null)
        {
            _defaultLoadingIndicator ??= new WkProgressIndicator
            {
                Variant = WkProgressIndicatorVariant.Circular,
                Size = WkSize.Medium,
            }.Center();

            if (progress.TryGetValue(out Progress.Ratio ratio))
            {
                _defaultLoadingIndicator.IsIndeterminate = false;
                _defaultLoadingIndicator.Progress = ratio.Percentage;
            }
            else if (progress.TryGetValue(out Progress.Steps steps))
            {
                _defaultLoadingIndicator.IsIndeterminate = false;
                _defaultLoadingIndicator.Progress = steps.Percentage;
            }
            else
            {
                _defaultLoadingIndicator.IsIndeterminate = IsLoaded;
            }

            _appliedLoadingTemplate = null;
            _loadingViewContainer.Content = _defaultLoadingIndicator;
            return;
        }

        StopDefaultLoadingAnimation();
        ApplyContainerContent(
            _loadingViewContainer,
            resolvedTemplate,
            LoadingContent,
            progress,
            ref _appliedLoadingTemplate
        );
    }

    private void ShowError(Exception error)
    {
        StopDefaultLoadingAnimation();
        _dataContentViewContainer.IsVisible = false;
        _loadingViewContainer.IsVisible = false;
        _errorViewContainer.IsVisible = true;

        ApplyContainerContent(
            _errorViewContainer,
            ErrorTemplate,
            ErrorContent,
            error,
            ref _appliedErrorTemplate
        );
    }

    private void ApplyContainerContent(
        ContentView container,
        DataTemplate? template,
        View? fallbackContent,
        object? bindingContext,
        ref DataTemplate? appliedTemplate
    )
    {
        DataTemplate? resolvedTemplate = template is DataTemplateSelector selector
            ? selector.SelectTemplate(bindingContext, this)
            : template;

        if (resolvedTemplate is not null)
        {
            if (
                ReferenceEquals(resolvedTemplate, appliedTemplate)
                && container.Content is View existingView
            )
            {
                existingView.BindingContext = bindingContext;
            }
            else if (resolvedTemplate.CreateContent() is View newView)
            {
                newView.BindingContext = bindingContext;
                container.Content = newView;
                appliedTemplate = resolvedTemplate;
            }
            else
            {
                appliedTemplate = null;
                container.Content = fallbackContent;
            }
        }
        else
        {
            appliedTemplate = null;
            container.Content = fallbackContent;
        }
    }

    private void StopDefaultLoadingAnimation()
    {
        _defaultLoadingIndicator?.IsIndeterminate = false;
    }
}
