// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHost.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;
using NavigationPage = Sundew.Navigation.NavigationPage;

/// <summary>
/// Shows the current page of a navigator inside a page of MAUI, for example that of a nested navigator in a tab.
/// The view is the one added for the view model, see <see cref="NavigationBuilder.AddView{TViewModel}"/>, or comes from <see cref="ViewTemplateSelector"/>.
/// </summary>
/// <remarks>
/// The outermost navigator belongs in a <see cref="NavigationHostPage"/>, which carries out back requests for the navigators in it as well. Where it is shown with this instead, the page around it has to call <see cref="NavigationSession.GoBackAsync"/>.
/// </remarks>
public class NavigationHost : Grid
{
    /// <summary>
    /// Defines the <see cref="Navigator"/> property.
    /// </summary>
    public static readonly BindableProperty NavigatorProperty = BindableProperty.Create(
        nameof(Navigator),
        typeof(INavigator),
        typeof(NavigationHost),
        propertyChanged: (d, _, _) => ((NavigationHost)d).connection.Update());

    /// <summary>
    /// Defines the <see cref="IsAnimated"/> property.
    /// </summary>
    public static readonly BindableProperty IsAnimatedProperty = BindableProperty.Create(nameof(IsAnimated), typeof(bool), typeof(NavigationHost), true);

    /// <summary>
    /// Defines the <see cref="ViewTemplateSelector"/> property.
    /// </summary>
    public static readonly BindableProperty ViewTemplateSelectorProperty = BindableProperty.Create(nameof(ViewTemplateSelector), typeof(DataTemplateSelector), typeof(NavigationHost));

    private const uint TransitionLength = 125;
    private readonly NavigatorConnection connection;
    private PagePresenter? presenter;
    private PagePresenter? leavingPresenter;

    /// <summary>
    /// Initializes a new instance of the <see cref="NavigationHost"/> class.
    /// </summary>
    public NavigationHost()
    {
        // The pages in it keep their distance to the edges of the screen themselves.
        this.SafeAreaEdges = SafeAreaEdges.None;
        this.connection = new NavigatorConnection(this, () => this.Navigator, this.Show);
        this.Unloaded += (_, _) => this.EndTransition();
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
    /// Gets or sets a value indicating whether one page gives way to the next with a short cross fade. The default is <c>true</c>.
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

    /// <inheritdoc/>
    protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(this.Window))
        {
            this.connection.Update();
        }
    }

    private void Show(NavigationPage? newPage, NavigationMode? mode)
    {
        this.EndTransition();
        View? view;
        try
        {
            view = newPage == null ? null : this.GetView(newPage);
        }
        catch
        {
            // The page before is not the current one any more, so it does not stay.
            this.Remove(this.presenter);
            this.presenter = null;
            throw;
        }

        if (view != null && this.presenter?.Content == view)
        {
            return;
        }

        var leaving = this.presenter;
        this.presenter = null;
        if (view != null)
        {
            this.presenter = new PagePresenter(newPage!) { Content = view };
            this.Children.Add(this.presenter);
        }

        if (leaving != null && this.presenter != null && mode != null && this.IsAnimated && this.IsLoaded && this.IsVisible)
        {
            this.RunTransition(leaving, this.presenter);
        }
        else
        {
            this.Remove(leaving);
        }
    }

    private View GetView(NavigationPage newPage)
    {
        var view = PageViews.Get(newPage, this);
        return view as View
            ?? throw PageViews.CannotShow(view, newPage, $"is a page, which only a {nameof(NavigationHostPage)} can show. Inside another page and in a dialog, a view is a {nameof(ContentView)} or another view.");
    }

    private async void RunTransition(PagePresenter leaving, PagePresenter coming)
    {
        this.leavingPresenter = leaving;
        leaving.InputTransparent = true;
        coming.Opacity = 0;
        await Task.WhenAll(leaving.FadeToAsync(0, TransitionLength, Easing.CubicOut), coming.FadeToAsync(1, TransitionLength, Easing.CubicOut));
        if (this.leavingPresenter == leaving)
        {
            this.EndTransition();
        }
    }

    private void EndTransition()
    {
        if (this.leavingPresenter is not { } leaving)
        {
            return;
        }

        this.leavingPresenter = null;
        leaving.CancelAnimations();
        this.Remove(leaving);
        this.presenter?.CancelAnimations();
        this.presenter?.Opacity = 1;
    }

    private void Remove(PagePresenter? removed)
    {
        if (removed != null)
        {
            this.Children.Remove(removed);
            removed.Release();
        }
    }
}
