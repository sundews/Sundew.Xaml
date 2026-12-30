// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHostPage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;
using NavigationPage = Sundew.Navigation.NavigationPage;

/// <summary>
/// Shows the pages of a navigator as pages of MAUI: every entry of its history up to the current one is a page on the stack of this one, so the transitions, the back button and the swipe back are those of the platform.
/// The view is the one added for the view model, see <see cref="NavigationBuilder.AddView{TViewModel}"/>, or comes from <see cref="ViewTemplateSelector"/>. It is a <see cref="Page"/> or any other view, which gets a page around it.
/// </summary>
/// <remarks>
/// <para>This is the page of a window, or of a tab. Inside another page a <see cref="NavigationHost"/> shows the pages of a navigator.</para>
/// <para>Entries whose pages are not in the <see cref="PageCache"/> have an empty page on the stack. The one below the current page keeps its view, which is what one sees while swiping back, and gets the view model that is created then.</para>
/// <para>The host of the outermost navigator saves the session when the app goes to the background and when the host leaves its window or the window closes.
/// An error while saving is written to <see cref="System.Diagnostics.Trace"/>, since nobody is there to handle it.</para>
/// </remarks>
public class NavigationHostPage : Microsoft.Maui.Controls.NavigationPage
{
    /// <summary>
    /// Defines the <see cref="Navigator"/> property.
    /// </summary>
    public static readonly BindableProperty NavigatorProperty = BindableProperty.Create(
        nameof(Navigator),
        typeof(INavigator),
        typeof(NavigationHostPage),
        propertyChanged: (d, _, _) => ((NavigationHostPage)d).connection.Update());

    /// <summary>
    /// Defines the <see cref="IsAnimated"/> property.
    /// </summary>
    public static readonly BindableProperty IsAnimatedProperty = BindableProperty.Create(nameof(IsAnimated), typeof(bool), typeof(NavigationHostPage), true);

    /// <summary>
    /// Defines the <see cref="ViewTemplateSelector"/> property.
    /// </summary>
    public static readonly BindableProperty ViewTemplateSelectorProperty = BindableProperty.Create(nameof(ViewTemplateSelector), typeof(DataTemplateSelector), typeof(NavigationHostPage));

    private readonly NavigatorConnection connection;
#if WINDOWS
    private readonly BackRequests backRequests;
#endif
    private List<StackEntry> entries = [];
    private Page[] pages;
    private bool isBackward;
    private bool isTransitionWanted;
    private bool isFollowing;
    private bool isSynchronizing;

    /// <summary>
    /// Initializes a new instance of the <see cref="NavigationHostPage"/> class.
    /// </summary>
    public NavigationHostPage()
        : base(new HostedPage())
    {
        // MAUI cannot show a navigation page without a page in it.
        this.pages = [this.CurrentPage];
        this.connection = new NavigatorConnection(this, () => this.Navigator, this.Show);

        // MAUI still has to finish the pop it tells about, and a page that comes back must not be part of that.
        this.Popped += (_, _) => this.Dispatcher.Dispatch(this.Follow);
        this.PoppedToRoot += (_, _) => this.Dispatcher.Dispatch(this.Follow);
#if WINDOWS
        this.backRequests = new BackRequests(this);
#endif
    }

    /// <summary>
    /// Gets or sets the navigator whose pages are shown.
    /// </summary>
    public INavigator? Navigator
    {
        get => (INavigator?)this.GetValue(NavigatorProperty);
        set => this.SetValue(NavigatorProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether pages come and go with the transition of the platform. The default is <c>true</c>. The first page never has one.
    /// </summary>
    public bool IsAnimated
    {
        get => (bool)this.GetValue(IsAnimatedProperty);
        set => this.SetValue(IsAnimatedProperty, value);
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
    /// Goes back in the innermost navigator that can, or closes a dialog.
    /// </summary>
    /// <returns><c>true</c>, if there was something to go back to.</returns>
    internal bool GoBack()
    {
        return this.Navigator?.Session is { } session && BackRequest.Start(session);
    }

    /// <inheritdoc/>
    protected override bool OnBackButtonPressed()
    {
        if (this.CurrentPage is not HostedPage && !PageViews.IsFrom(this, this.CurrentPage))
        {
            // A page the app itself has pushed goes the way it came.
            return base.OnBackButtonPressed();
        }

        // The page is asked first, as always in MAUI, unless it is on its way out already.
        return (this.CurrentPage == this.pages[^1] && this.CurrentPage.SendBackButtonPressed()) || this.GoBack();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(this.Window))
        {
            this.connection.Update();
        }
    }

    private static async Task ReleasedAsync(Page page)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.HandlerChanged += OnHandlerChanged;

        // An app can keep the handlers of its page, see HandlerProperties.DisconnectPolicy, and then there is nothing to wait for.
        await Task.WhenAny(completion.Task, Task.Delay(TimeSpan.FromMilliseconds(500)));
        page.HandlerChanged -= OnHandlerChanged;

        void OnHandlerChanged(object? sender, EventArgs e) => completion.TrySetResult();
    }

    private void Show(NavigationPage? newPage, NavigationMode? mode)
    {
        this.isBackward = mode is NavigationMode.Back or NavigationMode.Close;
        this.isTransitionWanted = mode is not (null or NavigationMode.Restored) && !this.isFollowing;
        try
        {
            this.UpdateEntries(newPage);
        }
        catch
        {
            // The page before is not the current one any more, so it does not stay.
            this.UpdateEntries(null);
            throw;
        }
        finally
        {
            this.Synchronize();
        }
    }

    private void UpdateEntries(NavigationPage? newPage)
    {
        if (newPage == null || this.Navigator is not { } navigator)
        {
            this.entries = [];
            this.pages = [new HostedPage()];
            return;
        }

        var current = this.GetEntry(newPage);
        var newEntries = new List<StackEntry>();
        var backStack = navigator.BackStack;
        for (var i = 0; i < backStack.Count; i++)
        {
            var entry = this.FindEntry(backStack[i]) ?? new StackEntry(backStack[i].Key);
            if (i < backStack.Count - 1)
            {
                entry.ReleaseFormerView();
            }

            newEntries.Add(entry);
        }

        newEntries.Add(current);
        this.pages = newEntries.Select(x => x.Container).ToArray();

        // Not on the stack, but the views are still there when the pages are gone forward to.
        newEntries.AddRange(navigator.ForwardStack.Select(this.FindEntry).OfType<StackEntry>().Where(x => x.IsKept));
        this.entries = newEntries;
    }

    private StackEntry GetEntry(NavigationPage newPage)
    {
        var entry = this.FindEntry(newPage.Entry)

            // The empty page that is there before anything is shown becomes the first one.
            ?? new StackEntry(newPage.Entry.Key, this.entries.Count == 0 && this.pages is [HostedPage { View: null } empty] ? empty : null);
        var view = PageViews.Get(newPage, this, entry.FormerView);
        if (view is Microsoft.Maui.Controls.NavigationPage or Shell)
        {
            throw PageViews.CannotShow(view, newPage, $"cannot be inside a {nameof(NavigationHostPage)}, which is a navigation page itself.");
        }

        entry.SetView(newPage, view);
        return entry;
    }

    private StackEntry? FindEntry(NavigationEntry navigationEntry)
    {
        return this.entries.Find(x => x.Key == navigationEntry.Key);
    }

    /// <summary>
    /// Brings the stack in line with the navigator, one step after the other because each waits for its transition. The navigator can be somewhere else again by then.
    /// </summary>
    private async void Synchronize()
    {
        if (this.isSynchronizing)
        {
            return;
        }

        this.isSynchronizing = true;
        try
        {
            while (this.CurrentPage != this.pages[^1])
            {
                await this.ShowTopAsync(this.pages[^1]);
            }

            this.UpdateStackBelow();
        }
        finally
        {
            this.isSynchronizing = false;
        }
    }

    private async Task ShowTopAsync(Page top)
    {
        var stack = this.Navigation.NavigationStack;
        if (!stack.Contains(top) && top.Handler != null)
        {
            // It was popped a moment ago, and MAUI takes its handlers away once it is off the screen, also if it is on the stack again by then.
            await ReleasedAsync(top);
            if (top != this.pages[^1])
            {
                return;
            }
        }

        var isAnimated = this.IsAnimated && this.isTransitionWanted;
        if (!stack.Contains(top))
        {
            if (!this.isBackward)
            {
                await this.Navigation.PushAsync(top, isAnimated);
                return;
            }

            this.Navigation.InsertPageBefore(top, stack[^1]);
        }

        // Only the page on top can leave with a transition, and it goes straight to the one that is shown next.
        foreach (var page in stack.SkipWhile(x => x != top).Skip(1).SkipLast(1).ToArray())
        {
            this.Navigation.RemovePage(page);
        }

        await this.Navigation.PopAsync(isAnimated);
    }

    private void UpdateStackBelow()
    {
        var stack = this.Navigation.NavigationStack;
        foreach (var page in stack.Except(this.pages).ToArray())
        {
            this.Navigation.RemovePage(page);
        }

        for (var i = this.pages.Length - 2; i >= 0; i--)
        {
            if (!stack.Contains(this.pages[i]))
            {
                this.Navigation.InsertPageBefore(this.pages[i], this.pages[i + 1]);
            }
        }
    }

    /// <summary>
    /// Lets the navigator go where the user went, which on iOS is only known afterwards: by swiping back, or with the back button if the view is a page of its own.
    /// </summary>
    private async void Follow()
    {
        var position = Array.IndexOf(this.pages, this.CurrentPage);
        if (this.isSynchronizing || this.isFollowing || position < 0 || position == this.pages.Length - 1 || this.Navigator is not { } navigator)
        {
            return;
        }

        this.isFollowing = true;
        try
        {
            await navigator.GoBackAsync(this.pages.Length - 1 - position);
        }
        finally
        {
            this.isFollowing = false;

            // A page that refused to be left comes back.
            this.isBackward = false;
            this.isTransitionWanted = true;
            this.Synchronize();
        }
    }
}
