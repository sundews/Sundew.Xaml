// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHost.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.Collections;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Shows the current page of a navigator. The view is the one added for the view model, see <see cref="NavigationBuilder.AddView{TViewModel}"/>, or comes from a data template for its type.
/// </summary>
/// <remarks>
/// The outermost host in a window carries out back requests, see <see cref="NavigationSession.GoBackAsync"/>.
/// The host of the outermost navigator saves the session when the host goes off the screen, as it does when its window closes, and when Windows ends the session of the user.
/// An error while saving is written to <see cref="System.Diagnostics.Trace"/>, since nobody is there to handle it.
/// </remarks>
public class NavigationHost : FrameworkElement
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

    private readonly VisualCollection children;
    private INavigator? connectedNavigator;
    private NavigationPage? page;
    private PagePresenter? presenter;
    private PagePresenter? leavingPresenter;
    private (IPageTransition Transition, bool IsForward)? pendingTransition;
    private CancellationTokenSource? runningTransition;
    private BackRequests? backRequests;
    private SessionSaver? sessionSaver;
    private bool isConnected;

    static NavigationHost()
    {
        // A page that slides must not cover what is beside the host.
        ClipToBoundsProperty.OverrideMetadata(typeof(NavigationHost), new FrameworkPropertyMetadata(true));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NavigationHost"/> class.
    /// </summary>
    public NavigationHost()
    {
        this.children = new VisualCollection(this);

        // Unlike Loaded and Unloaded this comes at once, so the first layout has the page and the session is saved before the process ends.
        PresentationSource.AddSourceChangedHandler(this, this.OnSourceChanged);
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
    /// Gets the host whose page opened the dialog that this one shows. It is asked for data templates too, since a dialog is outside its resources.
    /// </summary>
    internal NavigationHost? OwnerHost { get; init; }

    /// <summary>
    /// Gets what takes the keyboard, so Tab goes to the first control of the page.
    /// </summary>
    internal UIElement FocusTarget => this.presenter ?? (UIElement)this;

    /// <inheritdoc/>
    protected override int VisualChildrenCount => this.children.Count;

    /// <inheritdoc/>
    protected override IEnumerator LogicalChildren => this.children.GetEnumerator();

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index) => this.children[index];

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = default(Size);
        foreach (UIElement child in this.children)
        {
            child.Measure(availableSize);
            size = new Size(Math.Max(size.Width, child.DesiredSize.Width), Math.Max(size.Height, child.DesiredSize.Height));
        }

        return size;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in this.children)
        {
            child.Arrange(new Rect(finalSize));
        }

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
            Page => throw new InvalidOperationException($"The view {view.GetType()} of {page.ViewModel.GetType()} is a {typeof(Page)}, which only a {typeof(Frame)} can show. Use a {typeof(UserControl)}."),
            FrameworkElement element => element,
            _ => throw new InvalidOperationException($"The view {view.GetType()} of {page.ViewModel.GetType()} is not a control."),
        };
    }

    private void OnSourceChanged(object sender, SourceChangedEventArgs e)
    {
        if (this.isConnected)
        {
            this.Disconnect();
        }

        if (e.NewSource != null)
        {
            this.Connect(e.NewSource);
        }
    }

    private void OnNavigatorChanged()
    {
        if (this.isConnected && PresentationSource.FromVisual(this) is { } source)
        {
            this.Disconnect();
            this.Connect(source);
        }
    }

    private void Connect(PresentationSource source)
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
        if (!ElementTree.GetAncestors(this).OfType<NavigationHost>().Any())
        {
            this.backRequests = new BackRequests(source.RootVisual as UIElement ?? this, navigator.Session);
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

        if (this.presenter == null || this.presenter.Child != view)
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
        var hadFocus = ElementTree.HasFocus(this);
        var hadKeyboard = this.IsKeyboardFocusWithin;
        var leaving = this.presenter;
        this.presenter = null;
        if (view != null)
        {
            // Another host can still have the view, for example that of a window which was closed.
            if (view.Parent is PagePresenter previousPresenter)
            {
                previousPresenter.Child = null;
            }

            this.presenter = new PagePresenter { Child = view };
            this.AddLogicalChild(this.presenter);
            this.children.Add(this.presenter);
        }

        if (hadFocus && this.presenter != null)
        {
            // Otherwise the page that was left keeps the keyboard, and Tab starts over at the top of the window.
            ElementTree.Focus(this.presenter, hadKeyboard);
        }

        if (leaving != null && this.presenter != null && mode is { } newMode && this.IsVisible && this.GetTransition(newMode) is { } transition)
        {
            leaving.IsHitTestVisible = false;
            this.leavingPresenter = leaving;
            this.pendingTransition = (transition, newMode is not (NavigationMode.Back or NavigationMode.Close));
        }
        else
        {
            this.Remove(leaving);
        }

        this.InvalidateMeasure();
        this.InvalidateArrange();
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
            : this.FindViewTemplate(viewModel.GetType()) is { } template
                ? new ContentPresenter { Content = viewModel, ContentTemplate = template }
                : throw new InvalidOperationException($"There is no view for {viewModel.GetType()}. Add one with {nameof(NavigationBuilder)}.{nameof(NavigationBuilder.AddView)}, let the generator do it, or add a data template.");
        view.DataContext = viewModel;
        newPage.View = view;
        return view;
    }

    private DataTemplate? FindViewTemplate(Type viewModelType)
    {
        for (var type = viewModelType; type != null && type != typeof(object); type = type.BaseType)
        {
            if (this.TryFindResource(new DataTemplateKey(type)) is DataTemplate template)
            {
                return template;
            }
        }

        return this.OwnerHost?.FindViewTemplate(viewModelType);
    }

    private void LeavePage()
    {
        if (this.page?.Host == this)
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
            this.children.Remove(removed);
            this.RemoveLogicalChild(removed);
            removed.Child = null;
            this.InvalidateMeasure();
        }
    }
}
