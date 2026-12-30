// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHost.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;
using NavigationPage = Sundew.Navigation.NavigationPage;

/// <summary>
/// Shows the current page of a navigator. The view is the one added for the view model, see <see cref="NavigationBuilder.AddView{TViewModel}"/>, or comes from a data template.
/// </summary>
/// <remarks>
/// The outermost host in a window or on a screen carries out back requests, see <see cref="NavigationSession.GoBackAsync"/>.
/// The host of the outermost navigator saves the session when the app goes to the background and when the host goes off the screen, as it does when its window closes.
/// An error while saving is logged, since nobody is there to handle it.
/// </remarks>
public class NavigationHost : Control
{
    /// <summary>
    /// Defines the <see cref="Navigator"/> property.
    /// </summary>
    public static readonly StyledProperty<INavigator?> NavigatorProperty =
        AvaloniaProperty.Register<NavigationHost, INavigator?>(nameof(Navigator));

    /// <summary>
    /// Defines the <see cref="PageTransition"/> property.
    /// </summary>
    public static readonly StyledProperty<IPageTransition?> PageTransitionProperty =
        AvaloniaProperty.Register<NavigationHost, IPageTransition?>(nameof(PageTransition), new DefaultPageTransition());

    private INavigator? connectedNavigator;
    private NavigationPage? page;
    private PagePresenter? presenter;
    private PagePresenter? leavingPresenter;
    private (IPageTransition Transition, bool IsForward)? pendingTransition;
    private CancellationTokenSource? runningTransition;
    private TopLevel? backSource;
    private SessionSaver? sessionSaver;

    static NavigationHost()
    {
        ClipToBoundsProperty.OverrideDefaultValue<NavigationHost>(true);
    }

    /// <summary>
    /// Gets or sets the navigator whose current page is shown.
    /// </summary>
    public INavigator? Navigator
    {
        get => this.GetValue(NavigatorProperty);
        set => this.SetValue(NavigatorProperty, value);
    }

    /// <summary>
    /// Gets or sets how one page gives way to the next, or <c>null</c> for no animation. Going back plays it in reverse. The default is a short cross fade.
    /// </summary>
    public IPageTransition? PageTransition
    {
        get => this.GetValue(PageTransitionProperty);
        set => this.SetValue(PageTransitionProperty, value);
    }

    /// <summary>
    /// Gives the keyboard to the page, so Tab goes to its first control.
    /// </summary>
    internal void FocusPage()
    {
        if (this.presenter is { IsKeyboardFocusWithin: false } shown)
        {
            shown.Focus();
        }
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (this.FindAncestorOfType<NavigationHost>() == null && TopLevel.GetTopLevel(this) is { } topLevel)
        {
            this.backSource = topLevel;
            topLevel.AddHandler(TopLevel.BackRequestedEvent, this.OnBackRequested);
        }

        this.Connect();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        this.backSource?.RemoveHandler(TopLevel.BackRequestedEvent, this.OnBackRequested);
        this.backSource = null;
        this.Disconnect();
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == NavigatorProperty && this.IsAttachedToVisualTree())
        {
            this.Disconnect();
            this.Connect();
        }
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        if (this.pendingTransition is { } pending)
        {
            // A slide needs to know how far it goes, so it starts when both pages have their place.
            this.pendingTransition = null;
            this.RunTransition(pending.Transition, pending.IsForward);
        }

        return size;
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

    private static Control ToView(object view, NavigationPage page)
    {
        return view switch
        {
            TopLevel => throw new InvalidOperationException($"The view {view.GetType()} of {page.ViewModel.GetType()} is a window. A view is a control, also when it is shown as a dialog."),
            Control control => control,
            _ => throw new InvalidOperationException($"The view {view.GetType()} of {page.ViewModel.GetType()} is not a control."),
        };
    }

    private void Connect()
    {
        this.connectedNavigator = this.Navigator;
        if (this.connectedNavigator is not { } navigator)
        {
            this.Show(null, null);
            return;
        }

        navigator.Navigated += this.OnNavigated;
        navigator.PropertyChanged += this.OnNavigatorPropertyChanged;
        if (navigator.Session.Navigator == navigator)
        {
            this.sessionSaver = new AppSessionSaver(navigator.Session);
        }

        this.Show(navigator.CurrentPage, null);
    }

    private void Disconnect()
    {
        this.EndTransition();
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

    private async void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (this.connectedNavigator?.Session is { CanGoBack: true } session)
        {
            e.Handled = true;
            await session.GoBackAsync();
        }
    }

    private void Show(NavigationPage? newPage, NavigationMode? mode)
    {
        this.EndTransition();
        Control? view;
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

        if (this.presenter?.Child != view || this.presenter == null)
        {
            this.Replace(view, mode);
        }

        if (newPage != null)
        {
            newPage.Host = this;
        }
    }

    private void Replace(Control? view, NavigationMode? mode)
    {
        var hadFocus = this.IsKeyboardFocusWithin;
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
            this.LogicalChildren.Add(this.presenter);
            this.VisualChildren.Add(this.presenter);
        }

        if (leaving != null && this.presenter != null && mode is { } newMode && this.IsEffectivelyVisible && this.GetTransition(newMode) is { } transition)
        {
            leaving.IsHitTestVisible = false;
            this.leavingPresenter = leaving;
            this.pendingTransition = (transition, newMode is not (NavigationMode.Back or NavigationMode.Close));
        }
        else
        {
            this.Remove(leaving);
        }

        if (hadFocus)
        {
            // Otherwise the page that was left keeps the keyboard, and Tab starts over at the top of the window.
            this.FocusPage();
        }

        this.InvalidateMeasure();
        this.InvalidateArrange();
    }

    private Control GetView(NavigationPage newPage)
    {
        if (newPage.View is { } existingView)
        {
            return ToView(existingView, newPage);
        }

        var viewModel = newPage.ViewModel;
        var view = newPage.CreateView() is { } createdView
            ? ToView(createdView, newPage)
            : this.FindDataTemplate(viewModel)?.Build(viewModel)
              ?? throw new InvalidOperationException($"There is no view for {viewModel.GetType()}. Add one with {nameof(NavigationBuilder)}.{nameof(NavigationBuilder.AddView)}, let the generator do it, or add a data template.");
        view.DataContext = viewModel;
        newPage.View = view;
        return view;
    }

    private void LeavePage()
    {
        if (this.page?.Host == this)
        {
            this.page.Host = null;
        }

        this.page = null;
    }

    private async void RunTransition(IPageTransition transition, bool isForward)
    {
        using var cancellation = new CancellationTokenSource();
        this.runningTransition = cancellation;
        try
        {
            await transition.Start(this.leavingPresenter, this.presenter, isForward, cancellation.Token);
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
            this.VisualChildren.Remove(removed);
            this.LogicalChildren.Remove(removed);
            removed.Child = null;
        }
    }
}
