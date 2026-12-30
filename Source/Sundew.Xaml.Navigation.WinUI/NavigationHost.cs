// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHost.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;
using Windows.Foundation;
#if SUNDEW_WINUI
using Microsoft.UI.Windowing;
#endif

/// <summary>
/// Shows the current page of a navigator. The view is the one added for the view model, see <see cref="NavigationBuilder.AddView{TViewModel}"/>, or comes from <see cref="ViewTemplateSelector"/>.
/// </summary>
/// <remarks>
/// The outermost host in a window or on a screen carries out back requests, see <see cref="NavigationSession.GoBackAsync"/>.
/// The host of the outermost navigator saves the session when the app goes to the background and when the host goes off the screen, as it does when its window closes.
/// An error while saving is written to <see cref="System.Diagnostics.Trace"/>, since nobody is there to handle it.
/// </remarks>
public partial class NavigationHost : Panel
{
    /// <summary>
    /// Defines the <see cref="Navigator"/> property.
    /// </summary>
    public static readonly DependencyProperty NavigatorProperty = DependencyProperty.Register(
        nameof(Navigator),
        typeof(INavigator),
        typeof(NavigationHost),
        new PropertyMetadata(null, (d, _) => ((NavigationHost)d).OnNavigatorChanged()));

    /// <summary>
    /// Defines the <see cref="PageTransition"/> property.
    /// </summary>
    public static readonly DependencyProperty PageTransitionProperty = DependencyProperty.Register(
        nameof(PageTransition),
        typeof(IPageTransition),
        typeof(NavigationHost),
        new PropertyMetadata(new DefaultPageTransition()));

    /// <summary>
    /// Defines the <see cref="ViewTemplateSelector"/> property.
    /// </summary>
    public static readonly DependencyProperty ViewTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ViewTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(NavigationHost),
        new PropertyMetadata(null));

    private INavigator? connectedNavigator;
    private NavigationPage? page;
    private PagePresenter? presenter;
    private PagePresenter? leavingPresenter;
    private (IPageTransition Transition, bool IsForward)? pendingTransition;
    private CancellationTokenSource? runningTransition;
    private BackRequests? backRequests;
    private SessionSaver? sessionSaver;
    private bool isConnected;
#if SUNDEW_WINUI
    private AppWindow? appWindow;
#endif

    /// <summary>
    /// Initializes a new instance of the <see cref="NavigationHost"/> class.
    /// </summary>
    public NavigationHost()
    {
        // Otherwise the keys for going back are shown in a tooltip over every page.
        this.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
        this.Loaded += this.OnLoaded;
        this.Unloaded += this.OnUnloaded;
    }

    /// <summary>
    /// Gets or sets the navigator whose current page is shown.
    /// </summary>
    public INavigator? Navigator
    {
        get => (INavigator?)this.GetValue(NavigatorProperty);
        set => this.SetValue(NavigatorProperty, value);
    }

    /// <summary>
    /// Gets or sets how one page gives way to the next, or <c>null</c> for no animation. Going back plays it in reverse. The default is a short cross fade.
    /// </summary>
    public IPageTransition? PageTransition
    {
        get => (IPageTransition?)this.GetValue(PageTransitionProperty);
        set => this.SetValue(PageTransitionProperty, value);
    }

    /// <summary>
    /// Gets or sets what finds the data template of a view model without a view of its own. The hosts of nested navigators and of dialogs use it too, unless they have one.
    /// </summary>
    public DataTemplateSelector? ViewTemplateSelector
    {
        get => (DataTemplateSelector?)this.GetValue(ViewTemplateSelectorProperty);
        set => this.SetValue(ViewTemplateSelectorProperty, value);
    }

    /// <summary>
    /// Gives the keyboard to the page, so Tab goes to its first control.
    /// </summary>
    internal void FocusPage()
    {
        if (this.presenter is { } shown && !VisualTree.HasFocus(shown))
        {
            shown.TakeFocus();
        }
    }

    internal DataTemplateSelector? FindViewTemplateSelector()
    {
        return this.ViewTemplateSelector ?? VisualTree.GetAncestors(this).OfType<NavigationHost>().Select(x => x.ViewTemplateSelector).FirstOrDefault(x => x != null);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = default(Size);
        foreach (var child in this.Children)
        {
            child.Measure(availableSize);
            size = new Size(Math.Max(size.Width, child.DesiredSize.Width), Math.Max(size.Height, child.DesiredSize.Height));
        }

        return size;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var bounds = new Rect(0, 0, finalSize.Width, finalSize.Height);
        foreach (var child in this.Children)
        {
            child.Arrange(bounds);
        }

        // A page that slides must not cover what is beside the host.
        this.Clip = new RectangleGeometry { Rect = bounds };
        if (this.pendingTransition is { } pending && this.leavingPresenter is { } leaving && this.presenter is { } coming)
        {
            // A slide needs to know how far it goes, so it starts when both pages have their place.
            this.pendingTransition = null;
            this.RunTransition(pending.Transition, leaving, coming, pending.IsForward);
        }

        return finalSize;
    }

    /// <summary>
    /// Gets the transition to the page that is about to be shown. Override this to use another one for some modes.
    /// </summary>
    /// <param name="mode">How the page is navigated to.</param>
    /// <returns>The transition, or <c>null</c> for no animation.</returns>
    protected virtual IPageTransition? GetTransition(NavigationMode mode)
    {
        return this.PageTransition;
    }

    private static FrameworkElement ToView(object view, NavigationPage page)
    {
        return view switch
        {
            Window => throw new InvalidOperationException($"The view {view.GetType()} of {page.ViewModel.GetType()} is a window. A view is a control, also when it is shown as a dialog."),
            FrameworkElement element => element,
            _ => throw new InvalidOperationException($"The view {view.GetType()} of {page.ViewModel.GetType()} is not a control."),
        };
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (this.isConnected)
        {
            return;
        }

#if SUNDEW_WINUI
        if (this.XamlRoot.ContentIslandEnvironment is { } environment)
        {
            // A window that is closed does not unload its content.
            this.appWindow = AppWindow.GetFromWindowId(environment.AppWindowId);
            this.appWindow?.Destroying += this.OnWindowDestroying;
        }
#endif

        this.Connect();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // Unloaded can come after Loaded when an element is moved: it is still shown.
        if (!this.IsLoaded)
        {
            this.Leave();
        }
    }

#if SUNDEW_WINUI
    private void OnWindowDestroying(AppWindow sender, object args)
    {
        this.Leave();

        // Another host can only show the view if it is taken out before its window is gone.
        this.Remove(this.presenter);
        this.presenter = null;
    }
#endif

    private void OnNavigatorChanged()
    {
        if (this.isConnected)
        {
            this.Disconnect();
            this.Connect();
        }
    }

    private void Leave()
    {
#if SUNDEW_WINUI
        this.appWindow?.Destroying -= this.OnWindowDestroying;
        this.appWindow = null;
#endif
        if (this.isConnected)
        {
            this.Disconnect();
        }
    }

    private void Connect()
    {
        this.isConnected = true;
        this.connectedNavigator = this.Navigator;
        if (this.connectedNavigator is not { } navigator)
        {
            this.Show(null, null);
            return;
        }

        navigator.Navigated += this.OnNavigated;
        navigator.PropertyChanged += this.OnNavigatorPropertyChanged;
        if (!VisualTree.GetAncestors(this).OfType<NavigationHost>().Any())
        {
            this.backRequests = new BackRequests(this, navigator.Session);
        }

        if (navigator.Session.Navigator == navigator)
        {
            this.sessionSaver = new AppSessionSaver(navigator.Session);
        }

        this.Show(navigator.CurrentPage, null);
    }

    private void Disconnect()
    {
        this.isConnected = false;
        this.EndTransition();
        this.backRequests?.Dispose();
        this.backRequests = null;
        if (this.connectedNavigator is { } navigator)
        {
            navigator.Navigated -= this.OnNavigated;
            navigator.PropertyChanged -= this.OnNavigatorPropertyChanged;
            this.connectedNavigator = null;
        }

        this.LeavePage();
        this.sessionSaver?.Dispose();
        this.sessionSaver = null;
    }

    private void OnNavigated(object? sender, NavigatedEventArgs e)
    {
        this.Show(this.connectedNavigator?.CurrentPage, e.Mode);
    }

    private void OnNavigatorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // A session that could not be restored leaves no page. Any other change is followed by Navigated, which tells how to get there.
        if (e.PropertyName == nameof(INavigator.CurrentPage) && this.connectedNavigator?.CurrentPage == null)
        {
            this.Show(null, null);
        }
    }

    private void Show(NavigationPage? newPage, NavigationMode? mode)
    {
        this.EndTransition();
        FrameworkElement? view;
        try
        {
            view = newPage == null ? null : this.GetView(newPage);
        }
        catch
        {
            // The page before is not the current one any more, so it does not stay.
            this.LeavePage();
            this.Remove(this.presenter);
            this.presenter = null;
            throw;
        }

        if (this.page != newPage)
        {
            this.LeavePage();
            this.page = newPage;
        }

        if (this.presenter == null || !ReferenceEquals(this.presenter.Content, view))
        {
            this.Replace(view, mode);
        }

        if (newPage != null)
        {
            newPage.Host = this;
        }
    }

    private void Replace(FrameworkElement? view, NavigationMode? mode)
    {
        var hadFocus = VisualTree.HasFocus(this);
        var leaving = this.presenter;
        this.presenter = null;
        if (view != null)
        {
            // Another host can still have the view, for example that of a window which was closed.
            if (view.Parent is PagePresenter previousPresenter)
            {
                previousPresenter.Content = null!;
            }

            this.presenter = new PagePresenter { Content = view };
            this.Children.Add(this.presenter);
        }

        if (hadFocus)
        {
            // Otherwise the page that was left keeps the keyboard, or the framework picks another place for it.
            this.FocusPage();
        }

        if (leaving != null && this.presenter != null && mode is { } newMode && VisualTree.IsVisible(this) && this.GetTransition(newMode) is { } transition)
        {
            leaving.IsHitTestVisible = false;
            this.leavingPresenter = leaving;
            this.pendingTransition = (transition, newMode is not (NavigationMode.Back or NavigationMode.Close));
            this.InvalidateArrange();
        }
        else
        {
            this.Remove(leaving);
        }
    }

    private FrameworkElement GetView(NavigationPage newPage)
    {
        if (newPage.View is { } existingView)
        {
            return ToView(existingView, newPage);
        }

        var viewModel = newPage.ViewModel;
        var view = newPage.CreateView() is { } createdView
            ? ToView(createdView, newPage)
            : this.CreateTemplatedView(viewModel)
              ?? throw new InvalidOperationException($"There is no view for {viewModel.GetType()}. Add one with {nameof(NavigationBuilder)}.{nameof(NavigationBuilder.AddView)}, let the generator do it, or set {nameof(this.ViewTemplateSelector)}.");
        view.DataContext = viewModel;
        newPage.View = view;
        return view;
    }

    private ContentControl? CreateTemplatedView(object viewModel)
    {
        return this.FindViewTemplateSelector()?.SelectTemplate(viewModel, this) is { } template
            ? new ContentControl
            {
                Content = viewModel,
                ContentTemplate = template,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                IsTabStop = false,
            }
            : null;
    }

    private void LeavePage()
    {
        if (ReferenceEquals(this.page?.Host, this))
        {
            this.page.Host = null;
        }

        this.page = null;
    }

    private async void RunTransition(IPageTransition transition, FrameworkElement from, FrameworkElement to, bool isForward)
    {
        using var cancellation = new CancellationTokenSource();
        this.runningTransition = cancellation;
        try
        {
            await transition.StartAsync(from, to, isForward, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // The next page is on its way.
        }
        finally
        {
            if (this.runningTransition == cancellation)
            {
                this.runningTransition = null;
                this.EndTransition();
            }
        }
    }

    private void EndTransition()
    {
        this.pendingTransition = null;
        var running = this.runningTransition;
        this.runningTransition = null;
        running?.Cancel();
        this.Remove(this.leavingPresenter);
        this.leavingPresenter = null;
    }

    private void Remove(PagePresenter? removed)
    {
        if (removed != null)
        {
            this.Children.Remove(removed);
            removed.Content = null!;
        }
    }
}
