// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VisibleEntries.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sundew.Base.Collections.Immutable;
using Sundew.Base.Identification;

/// <summary>
/// The entries that are on the screen: that of the outermost navigator, and those of the dialogs and nested navigators in its page.
/// Their keys say what an entry in the history of the browser showed, and the browser goes back by showing the same ones again.
/// </summary>
internal static class VisibleEntries
{
    private const char Separator = ',';

    /// <summary>
    /// Gets the keys.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <returns>The keys, which are empty if no page is shown.</returns>
    public static string GetKeys(NavigationSession session)
    {
        return string.Join(Separator, GetNavigators(session.Navigator).Select(x => GetKey(x.Current!)));
    }

    public static bool HasDialog(NavigationSession session)
    {
        return GetNavigators(session.Navigator).Any(x => x.CurrentPage!.Dialogs.Count > 0);
    }

    public static string GetOutermostKey(string keys)
    {
        return keys.Split(Separator)[0];
    }

    /// <summary>
    /// Gets the route to the innermost page, without state, which changes too often to be in an address. Dialogs are left out, since a link has nobody to give a result to.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <returns>The route.</returns>
    public static IdRoute GetRoute(NavigationSession session)
    {
        var path = new List<Id>();
        for (var navigator = session.Navigator; navigator?.Current is { } entry; navigator = navigator.CurrentPage!.Navigators.FirstOrDefault(x => x.HandlesBack))
        {
            path.Add(WithoutState(entry.Id));
        }

        return new IdRoute(path.ToValueList());
    }

    public static bool IsShown(NavigationSession session, IdRoute route)
    {
        return GetRoute(session).ToString() == new IdRoute(route.Path.Select(WithoutState).ToValueList()).ToString();
    }

    /// <summary>
    /// Determines whether nothing but a certain page is shown.
    /// </summary>
    /// <typeparam name="TViewModel">The type of its view model.</typeparam>
    /// <param name="session">The session.</param>
    /// <param name="parameters">Its parameters.</param>
    /// <returns><c>true</c>, if it is.</returns>
    public static bool IsShown<TViewModel>(NavigationSession session, ValueId? parameters)
    {
        if (session.Navigator.CurrentPage?.ViewModel is not TViewModel || GetRoute(session).Path.Count != 1)
        {
            return false;
        }

        // As text, since the values of a restored page are read and those of the app are not. A single value has no name.
        var expected = parameters == null ? null : parameters.Value as ComplexValue ?? new ComplexValue(new[] { new Argument(null, parameters) }.ToValueArray());
        var arguments = session.Navigator.Current!.Id.Arguments;
        return (arguments == null ? string.Empty : new ComplexValue(arguments.Items).ToString()) == (expected?.ToString() ?? string.Empty);
    }

    /// <summary>
    /// Determines whether something was opened that can be gone back from.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="previousKeys">The keys before.</param>
    /// <returns><c>true</c>, if a page went to a back stack or a dialog is new.</returns>
    public static bool IsOpened(NavigationSession session, string previousKeys)
    {
        var navigators = GetNavigators(session.Navigator).ToList();
        var left = previousKeys.Split(Separator).Except(navigators.Select(x => GetKey(x.Current!))).ToHashSet();
        return navigators.Any(x => x.BackStack.Any(entry => left.Contains(GetKey(entry))))
               || navigators.SelectMany(x => x.CurrentPage!.Dialogs).Any(x => x.Navigator.Current?.Key == x.Request.EntryKey && !previousKeys.Split(Separator).Contains(GetKey(x.Navigator.Current)));
    }

    /// <summary>
    /// Shows the entries with the keys, as far as they still are in the history of their navigators. Dialogs that were not open then are closed.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="keys">The keys.</param>
    /// <returns><c>false</c>, if a page refused to be left, otherwise <c>true</c>.</returns>
    public static ValueTask<bool> ShowAsync(NavigationSession session, string keys)
    {
        return ShowAsync(session.Navigator, keys.Split(Separator).ToHashSet());
    }

    private static async ValueTask<bool> ShowAsync(INavigator navigator, HashSet<string> keys)
    {
        if (navigator.Current is not { } current)
        {
            return true;
        }

        if (!keys.Contains(GetKey(current)))
        {
            var back = navigator.BackStack.Reverse().ToList().FindIndex(x => keys.Contains(GetKey(x)));
            var forward = navigator.ForwardStack.ToList().FindIndex(x => keys.Contains(GetKey(x)));
            if (back < 0 && forward < 0)
            {
                return true;
            }

            if (await (back >= 0 ? navigator.GoBackAsync(back + 1) : navigator.GoForwardAsync(forward + 1)) is not NavigationResult.Navigated)
            {
                return false;
            }
        }

        foreach (var dialog in navigator.CurrentPage?.Dialogs.Reverse() ?? [])
        {
            if (!await (HasAny(dialog.Navigator, keys) ? ShowAsync(dialog.Navigator, keys) : dialog.CloseAsync()))
            {
                return false;
            }
        }

        foreach (var nestedNavigator in navigator.CurrentPage?.Navigators.Where(x => x.HandlesBack) ?? [])
        {
            if (!await ShowAsync(nestedNavigator, keys))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasAny(INavigator navigator, HashSet<string> keys)
    {
        return navigator.BackStack.Concat(navigator.ForwardStack).Append(navigator.Current).Any(x => x != null && keys.Contains(GetKey(x)));
    }

    private static IEnumerable<INavigator> GetNavigators(INavigator navigator)
    {
        if (navigator.Current == null || navigator.CurrentPage is not { } page)
        {
            return [];
        }

        return page.Dialogs.Select(x => x.Navigator)
            .Concat(page.Navigators.Where(x => x.HandlesBack))
            .SelectMany(GetNavigators)
            .Prepend(navigator);
    }

    private static string GetKey(NavigationEntry entry)
    {
        return entry.Key.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static Id WithoutState(Id id)
    {
        return id with { Fragment = null };
    }
}
