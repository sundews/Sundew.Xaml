// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Interactions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Sundew.Xaml.Interactions.Internal;

/// <summary>
/// Gives touch and pen the context menus and tooltips an application already declares for the mouse. In
/// <see cref="InteractionMode.Unified"/> on a window or a root view, a sideways swipe asks for an element's context menu, as
/// a right click does, and a still hold shows its tooltip, as hovering does.
/// </summary>
/// <remarks>
/// Nothing is declared per element: an element that has a <see cref="Control.ContextMenu"/> or a
/// <see cref="Control.ContextFlyout"/> can be swiped, and an element that has a tooltip can be held. The swipe raises
/// the same <see cref="Avalonia.Input.InputElement.ContextRequestedEvent"/> as a right click and the context menu key,
/// so that whatever answers those answers the swipe too. An element may also have a command for a long swipe either
/// way, which a swipe that goes on past the menu runs, as a full swipe in a mail app archives a message. In
/// <see cref="InteractionMode.Unified"/>, an element may also give the hold to a command of its own, as a long press starts
/// selecting in a mail app; the hold then runs it instead of showing the tooltip, which the mouse and the keyboard still
/// show.
/// </remarks>
public static class Interactions
{
    /// <summary>
    /// Defines the Mode attached property, which sets how touch and pen ask for context menus and tooltips within an
    /// element. Set on a window or a root view, and possibly bound to a setting, since users may prefer either.
    /// </summary>
    public static readonly AttachedProperty<InteractionMode> ModeProperty =
        AvaloniaProperty.RegisterAttached<Control, InteractionMode>("Mode", typeof(Interactions));

    /// <summary>
    /// Defines the Options attached property, which sets the distances and times gestures are told apart by within an
    /// element that has <see cref="ModeProperty"/> set.
    /// </summary>
    public static readonly AttachedProperty<ContactRecognizerOptions> OptionsProperty =
        AvaloniaProperty.RegisterAttached<Control, ContactRecognizerOptions>(
            "Options",
            typeof(Interactions),
            ContactRecognizerOptions.Default);

    /// <summary>
    /// Defines the IsContextSwipeEnabled attached property. <see langword="true"/> lets an element that answers
    /// context requests itself, without a context menu, be swiped. <see langword="false"/> leaves an element and what
    /// is inside it to the platform, for elements that drag sideways themselves, such as sliders.
    /// </summary>
    public static readonly AttachedProperty<bool?> IsContextSwipeEnabledProperty =
        AvaloniaProperty.RegisterAttached<Control, bool?>("IsContextSwipeEnabled", typeof(Interactions));

    /// <summary>
    /// Defines the SwipeProgress attached property, which tells how far an element being swiped is towards opening its
    /// context menu, from 0 to 1, so that a hint can be faded in behind it.
    /// </summary>
    public static readonly AttachedProperty<double> SwipeProgressProperty =
        AvaloniaProperty.RegisterAttached<Control, double>("SwipeProgress", typeof(Interactions));

    /// <summary>
    /// Defines the SwipeHint attached property: the line a tooltip shown by a hold adds when the element also has a
    /// context menu, so that the slow gesture for learning teaches the fast one for acting. Inherited, so that it can be
    /// set once for a window, and <see langword="null"/> to add nothing.
    /// </summary>
    public static readonly AttachedProperty<string?> SwipeHintProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>(
            "SwipeHint",
            typeof(Interactions),
            "Swipe sideways for actions",
            inherits: true);

    /// <summary>
    /// Defines the SwipeLeftCommand attached property: what a long swipe to the left runs, with the element's data
    /// context as its parameter. A short swipe still asks for the context menu.
    /// </summary>
    public static readonly AttachedProperty<ICommand?> SwipeLeftCommandProperty =
        AvaloniaProperty.RegisterAttached<Control, ICommand?>("SwipeLeftCommand", typeof(Interactions));

    /// <summary>
    /// Defines the SwipeRightCommand attached property: what a long swipe to the right runs, with the element's data
    /// context as its parameter. A short swipe still asks for the context menu.
    /// </summary>
    public static readonly AttachedProperty<ICommand?> SwipeRightCommandProperty =
        AvaloniaProperty.RegisterAttached<Control, ICommand?>("SwipeRightCommand", typeof(Interactions));

    /// <summary>
    /// Defines the HoldCommand attached property: what a finger or a pen held still on the element runs in
    /// <see cref="InteractionMode.Unified"/>, with the element's data context as its parameter, instead of showing the
    /// element's tooltip. The tooltip is still shown for hovering and for the keyboard focus. In
    /// <see cref="InteractionMode.Platform"/> the hold is the platform's, which opens the context menu, and the command
    /// is not run.
    /// </summary>
    /// <remarks>
    /// The nearest element under the contact that has a tooltip or a hold command decides what a hold does, so that a
    /// button with a tooltip inside a row that selects on a hold still explains itself.
    /// </remarks>
    public static readonly AttachedProperty<ICommand?> HoldCommandProperty =
        AvaloniaProperty.RegisterAttached<Control, ICommand?>("HoldCommand", typeof(Interactions));

    /// <summary>
    /// Defines the IsLeftSwipeActionArmed attached property, which tells that releasing the swipe of an element now
    /// runs its <see cref="SwipeLeftCommandProperty"/>, so that what is revealed behind it can say so.
    /// </summary>
    public static readonly AttachedProperty<bool> IsLeftSwipeActionArmedProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsLeftSwipeActionArmed", typeof(Interactions));

    /// <summary>
    /// Defines the IsRightSwipeActionArmed attached property, which tells that releasing the swipe of an element now
    /// runs its <see cref="SwipeRightCommandProperty"/>, so that what is revealed behind it can say so.
    /// </summary>
    public static readonly AttachedProperty<bool> IsRightSwipeActionArmedProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsRightSwipeActionArmed", typeof(Interactions));

    /// <summary>
    /// Defines the Recognized event, raised on an element when the user asked for its context menu or its tooltip,
    /// whichever input they used.
    /// </summary>
    public static readonly RoutedEvent<InteractionRecognizedEventArgs> RecognizedEvent =
        RoutedEvent.Register<InteractionRecognizedEventArgs>("Recognized", RoutingStrategies.Bubble, typeof(Interactions));

    /// <summary>
    /// The class an element being swiped has.
    /// </summary>
    public const string SwipingClass = "swiping";

    /// <summary>
    /// The class an element being swiped has while releasing would open its context menu.
    /// </summary>
    public const string SwipeArmedClass = "swipe-armed";

    /// <summary>
    /// The class an element being swiped has while releasing would run its swipe action.
    /// </summary>
    public const string SwipeActionArmedClass = "swipe-action-armed";

    private static readonly AttachedProperty<InteractionHost?> HostProperty =
        AvaloniaProperty.RegisterAttached<Control, InteractionHost?>("Host", typeof(Interactions));

    static Interactions()
    {
        ModeProperty.Changed.AddClassHandler<Control>(OnModeChanged);
        OptionsProperty.Changed.AddClassHandler<Control>(OnOptionsChanged);

        // Elements that drag sideways themselves keep the drag, and keep the platform's long press for their menu. Text
        // boxes are not among them: their drag only moves the caret, which a tap and the caret handle also do.
        IsContextSwipeEnabledProperty.OverrideDefaultValue<Slider>(false);
        IsContextSwipeEnabledProperty.OverrideDefaultValue<ScrollBar>(false);
        IsContextSwipeEnabledProperty.OverrideDefaultValue<ToggleSwitch>(false);

        ToolTip.IsOpenProperty.Changed.AddClassHandler<Control>(InteractionHost.OnToolTipIsOpenChanged);
        ToolTip.ToolTipOpeningEvent.AddClassHandler<Control>(OnToolTipOpening);
    }

    /// <summary>
    /// Gets how touch and pen ask for context menus and tooltips within the element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The mode.</returns>
    public static InteractionMode GetMode(Control element) => element.GetValue(ModeProperty);

    /// <summary>
    /// Sets how touch and pen ask for context menus and tooltips within the element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The mode.</param>
    public static void SetMode(Control element, InteractionMode value) => element.SetValue(ModeProperty, value);

    /// <summary>
    /// Gets the distances and times gestures are told apart by.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The options.</returns>
    public static ContactRecognizerOptions GetOptions(Control element) => element.GetValue(OptionsProperty);

    /// <summary>
    /// Sets the distances and times gestures are told apart by.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The options.</param>
    public static void SetOptions(Control element, ContactRecognizerOptions value) => element.SetValue(OptionsProperty, value);

    /// <summary>
    /// Gets whether the element can be swiped for its context menu, or <see langword="null"/> to decide by whether it
    /// has one.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static bool? GetIsContextSwipeEnabled(Control element) => element.GetValue(IsContextSwipeEnabledProperty);

    /// <summary>
    /// Sets whether the element can be swiped for its context menu, or <see langword="null"/> to decide by whether it
    /// has one.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetIsContextSwipeEnabled(Control element, bool? value) => element.SetValue(IsContextSwipeEnabledProperty, value);

    /// <summary>
    /// Gets how far the element is being swiped towards opening its context menu, from 0 to 1.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The progress.</returns>
    public static double GetSwipeProgress(Control element) => element.GetValue(SwipeProgressProperty);

    /// <summary>
    /// Gets the line a tooltip shown by a hold adds when the element also has a context menu.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The hint.</returns>
    public static string? GetSwipeHint(Control element) => element.GetValue(SwipeHintProperty);

    /// <summary>
    /// Sets the line a tooltip shown by a hold adds when the element also has a context menu.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The hint, or <see langword="null"/> for none.</param>
    public static void SetSwipeHint(Control element, string? value) => element.SetValue(SwipeHintProperty, value);

    /// <summary>
    /// Gets what a long swipe to the left runs.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The command, or <see langword="null"/> for none.</returns>
    public static ICommand? GetSwipeLeftCommand(Control element) => element.GetValue(SwipeLeftCommandProperty);

    /// <summary>
    /// Sets what a long swipe to the left runs.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The command, or <see langword="null"/> for none.</param>
    public static void SetSwipeLeftCommand(Control element, ICommand? value) => element.SetValue(SwipeLeftCommandProperty, value);

    /// <summary>
    /// Gets what a long swipe to the right runs.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The command, or <see langword="null"/> for none.</returns>
    public static ICommand? GetSwipeRightCommand(Control element) => element.GetValue(SwipeRightCommandProperty);

    /// <summary>
    /// Sets what a long swipe to the right runs.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The command, or <see langword="null"/> for none.</param>
    public static void SetSwipeRightCommand(Control element, ICommand? value) => element.SetValue(SwipeRightCommandProperty, value);

    /// <summary>
    /// Gets what a finger or a pen held still on the element runs instead of showing its tooltip.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The command, or <see langword="null"/> for none.</returns>
    public static ICommand? GetHoldCommand(Control element) => element.GetValue(HoldCommandProperty);

    /// <summary>
    /// Sets what a finger or a pen held still on the element runs instead of showing its tooltip.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The command, or <see langword="null"/> for none.</param>
    public static void SetHoldCommand(Control element, ICommand? value) => element.SetValue(HoldCommandProperty, value);

    /// <summary>
    /// Gets a value indicating whether releasing the swipe of the element now runs its left swipe command.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static bool GetIsLeftSwipeActionArmed(Control element) => element.GetValue(IsLeftSwipeActionArmedProperty);

    /// <summary>
    /// Gets a value indicating whether releasing the swipe of the element now runs its right swipe command.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static bool GetIsRightSwipeActionArmed(Control element) => element.GetValue(IsRightSwipeActionArmedProperty);

    /// <summary>
    /// Adds a handler for the <see cref="RecognizedEvent"/>.
    /// </summary>
    /// <param name="element">The element to listen on.</param>
    /// <param name="handler">The handler.</param>
    public static void AddRecognizedHandler(Interactive element, EventHandler<InteractionRecognizedEventArgs> handler)
        => element.AddHandler(RecognizedEvent, handler);

    /// <summary>
    /// Removes a handler for the <see cref="RecognizedEvent"/>.
    /// </summary>
    /// <param name="element">The element to listen on.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveRecognizedHandler(Interactive element, EventHandler<InteractionRecognizedEventArgs> handler)
        => element.RemoveHandler(RecognizedEvent, handler);

    /// <summary>
    /// Sets how far the element is being swiped, and the classes that say whether it is being swiped and armed.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="progress">The progress, or 0 when the swipe is over.</param>
    /// <param name="isSwiping">Whether the element is being swiped.</param>
    /// <param name="isArmed">Whether releasing now opens the context menu.</param>
    /// <param name="armedAction">The way of the swipe action releasing now runs, or <see langword="null"/>.</param>
    internal static void SetSwipeState(Control element, double progress, bool isSwiping, bool isArmed, SwipeDirection? armedAction)
    {
        element.SetValue(SwipeProgressProperty, progress);
        element.SetValue(IsLeftSwipeActionArmedProperty, armedAction == SwipeDirection.Left);
        element.SetValue(IsRightSwipeActionArmedProperty, armedAction == SwipeDirection.Right);
        element.Classes.Set(SwipingClass, isSwiping);
        element.Classes.Set(SwipeArmedClass, isArmed);
        element.Classes.Set(SwipeActionArmedClass, armedAction != null);
    }

    /// <summary>
    /// Gets the command a long swipe of the element runs in <paramref name="direction"/>, if it can run now.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="direction">The way.</param>
    /// <returns>The command, or <see langword="null"/>.</returns>
    internal static ICommand? GetRunnableSwipeCommand(Control element, SwipeDirection direction)
    {
        var command = direction == SwipeDirection.Left ? GetSwipeLeftCommand(element) : GetSwipeRightCommand(element);
        return command?.CanExecute(element.DataContext) == true ? command : null;
    }

    /// <summary>
    /// Gets the ways the element has a swipe action that can run now.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The ways.</returns>
    internal static SwipeActions GetSwipeActions(Control element)
    {
        return (GetRunnableSwipeCommand(element, SwipeDirection.Left) != null ? SwipeActions.Left : SwipeActions.None)
            | (GetRunnableSwipeCommand(element, SwipeDirection.Right) != null ? SwipeActions.Right : SwipeActions.None);
    }

    /// <summary>
    /// Finds the element a swipe that starts on <paramref name="source"/> asks for the context menu of.
    /// </summary>
    /// <param name="source">The element the contact was pressed on.</param>
    /// <param name="root">The element interactions are enabled on, beyond which nothing is searched.</param>
    /// <returns>The nearest element with a context menu or a swipe command, or <see langword="null"/> when there is none
    /// or an element on the way leaves sideways drags to the platform.</returns>
    internal static Control? FindContextTarget(Control source, Control root)
    {
        foreach (var element in SelfAndAncestors(source, root))
        {
            var isContextSwipeEnabled = GetIsContextSwipeEnabled(element);
            if (isContextSwipeEnabled == false)
            {
                return null;
            }

            if (isContextSwipeEnabled == true
                || element.ContextMenu != null
                || element.ContextFlyout != null
                || GetSwipeLeftCommand(element) != null
                || GetSwipeRightCommand(element) != null)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the command a hold of the element runs, if it can run now.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The command, or <see langword="null"/>.</returns>
    internal static ICommand? GetRunnableHoldCommand(Control element)
    {
        var command = GetHoldCommand(element);
        return command?.CanExecute(element.DataContext) == true ? command : null;
    }

    /// <summary>
    /// Finds the element a hold that starts on <paramref name="source"/> asks something of, and what it asks for.
    /// </summary>
    /// <param name="source">The element the contact was pressed on.</param>
    /// <param name="root">The element interactions are enabled on, beyond which nothing is searched.</param>
    /// <returns>The nearest element with a hold command that can run now or a tooltip, and
    /// <see cref="ContactHold.Action"/> or <see cref="ContactHold.Help"/> for which; the command wins on an element that
    /// has both. <see langword="null"/> when there is none.</returns>
    internal static (Control Target, ContactHold Hold)? FindHoldTarget(Control source, Control root)
    {
        foreach (var element in SelfAndAncestors(source, root))
        {
            if (GetRunnableHoldCommand(element) != null)
            {
                return (element, ContactHold.Action);
            }

            if (ToolTip.GetTip(element) != null)
            {
                return (element, ContactHold.Help);
            }
        }

        return null;
    }

    /// <summary>
    /// Gets a value indicating whether an element between <paramref name="source"/> and <paramref name="root"/> leaves
    /// touch to the platform.
    /// </summary>
    /// <param name="source">The element the contact was pressed on.</param>
    /// <param name="root">The element interactions are enabled on.</param>
    /// <returns><see langword="true"/> when the platform handles the contact as it would without interactions.</returns>
    internal static bool IsLeftToPlatform(Control source, Control root)
    {
        foreach (var element in SelfAndAncestors(source, root))
        {
            if (GetIsContextSwipeEnabled(element) == false)
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<Control> SelfAndAncestors(Control source, Control root)
    {
        foreach (var visual in source.GetSelfAndVisualAncestors())
        {
            if (visual is Control control)
            {
                yield return control;
            }

            if (visual == root)
            {
                yield break;
            }
        }
    }

    private static void OnModeChanged(Control element, AvaloniaPropertyChangedEventArgs e)
    {
        element.GetValue(HostProperty)?.Dispose();
        element.SetValue(HostProperty, new InteractionHost(element, GetMode(element), GetOptions(element)));
    }

    private static void OnOptionsChanged(Control element, AvaloniaPropertyChangedEventArgs e)
    {
        if (element.GetValue(HostProperty) is { } host)
        {
            host.Dispose();
            element.SetValue(HostProperty, new InteractionHost(element, GetMode(element), GetOptions(element)));
        }
    }

    private static void OnToolTipOpening(Control element, CancelRoutedEventArgs e)
    {
        // The nearest root with interactions decides, as its recognizer is the one that saw the pointer.
        foreach (var visual in element.GetSelfAndVisualAncestors())
        {
            if (visual.GetValue(HostProperty) is { } host)
            {
                e.Cancel |= !host.AllowsToolTip(element);
                return;
            }
        }
    }
}
