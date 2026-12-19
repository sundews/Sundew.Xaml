// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionsDemo.axaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

using System;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Input.Platform;
using global::Avalonia.Interactivity;
using global::Avalonia.Markup.Xaml;
using Sundew.Xaml.Interactions;

public partial class InteractionsDemo : UserControl
{
    /// <summary>
    /// The width below which the log goes under the list, as on a phone.
    /// </summary>
    public const double NarrowWidth = 760;

    private PointerType lastPointerType = PointerType.Mouse;

    public InteractionsDemo()
    {
        this.InitializeComponent();
        this.DataContext = this.ViewModel;
        this.ModeBox.SelectionChanged += this.OnModeSelected;
        Interactions.AddRecognizedHandler(this, this.OnRecognized);

        // Held, the upload button opens its menu rather than showing its tooltip: the menu's items say what it does.
        Interactions.SetHoldCommand(this.UploadButton, new DelegateCommand<InteractionsDemoViewModel>(_ => this.OpenUploadMenu()));

        // Remembers which input was used last, so that the log can tell a finger from a pen, which ask the same way.
        this.AddHandler(PointerPressedEvent, this.OnAnyPointer, RoutingStrategies.Tunnel, handledEventsToo: true);
        this.AddHandler(PointerMovedEvent, this.OnAnyPointer, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    public InteractionsDemoViewModel ViewModel { get; } = new();

    /// <summary>
    /// Gets what holding a line of the log runs: it copies the line, as holding a message does in a chat app.
    /// </summary>
    public ICommand CopyLogEntryCommand => new DelegateCommand<LogEntry>(this.CopyLogEntry);

    private void OnModeSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (this.ModeBox.SelectedItem is not ComboBoxItem { Tag: InteractionMode mode })
        {
            return;
        }

        var isUnified = mode == InteractionMode.Unified;
        Interactions.SetMode(this, mode);
        this.Classes.Set("platform-menu", !isUnified);
        this.TouchMenu.Text = isUnified ? "Swipe sideways" : "Long press";
        this.TouchToolTip.Text = isUnified ? "Hold still" : "None";
        this.ModeNote.Text = isUnified
            ? "Swipe a file past the stop to act on it: left deletes, right adds it to favorites. Hold upload for its menu, or a log line to copy it."
            : "As the platform has it: hold for the menu, and no tooltips for touch. A long swipe still deletes or favorites.";
        this.ViewModel.AddLog(new LogEntry("Mode", $"{mode}", string.Empty));
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty)
        {
            this.Classes.Set("narrow", this.Bounds.Width < NarrowWidth);
        }
    }

    private static string Describe(object? source)
    {
        // A part of a control's template, such as the presenter inside a text box, is named by the control it is part of.
        while (source is Control { TemplatedParent: Control control })
        {
            source = control;
        }

        return source switch
        {
            Control { DataContext: FileItem file } control when ToolTip.GetTip(control) is string tip && tip != file.Name => $"{tip} ({file.Name})",
            Control { DataContext: FileItem file } => file.Name,
            Control { DataContext: LogEntry entry } control when ToolTip.GetTip(control) is not string => entry.Text,
            Control control when ToolTip.GetTip(control) is string tip => tip,
            Control { Name: { } name } => name,
            _ => source?.GetType().Name ?? "?",
        };
    }

    private static string DescribeInput(InteractionTrigger trigger, PointerType pointerType)
    {
        var input = pointerType switch
        {
            PointerType.Pen => "Pen",
            PointerType.Touch => "Touch",
            _ => "Mouse",
        };
        return trigger switch
        {
            InteractionTrigger.Swipe => $"{input} · swipe",
            InteractionTrigger.Hold => $"{input} · hold",
            InteractionTrigger.RightClick => pointerType == PointerType.Pen ? "Pen · barrel" : "Mouse · right",
            InteractionTrigger.Hover => $"{input} · hover",
            InteractionTrigger.ContextKey => "Keyboard · menu",
            InteractionTrigger.KeyboardFocus => "Keyboard · focus",
            _ => trigger.ToString(),
        };
    }

    private void OnAnyPointer(object? sender, PointerEventArgs e)
    {
        this.lastPointerType = e.Pointer.Type;
    }

    private void OnRecognized(object? sender, InteractionRecognizedEventArgs e)
    {
        var what = e.Outcome switch
        {
            InteractionOutcome.ContextMenu => "Menu",
            InteractionOutcome.SwipeAction => $"Swipe {e.Direction?.ToString().ToLowerInvariant()}",
            InteractionOutcome.HoldAction => "Hold",
            _ => "Tooltip",
        };
        var input = DescribeInput(e.Trigger, this.lastPointerType);
        if (e.Outcome == InteractionOutcome.SwipeAction)
        {
            input = input.Replace("swipe", "long swipe", StringComparison.Ordinal);
        }

        var timing = e.Elapsed is { } elapsed ? $"{elapsed.TotalMilliseconds:0} ms" : string.Empty;
        this.ViewModel.AddLog(new LogEntry(input, $"{what}: {Describe(e.Source)}", timing));
    }

    private void OnToolClicked(object? sender, RoutedEventArgs e)
    {
        this.ViewModel.AddLog(new LogEntry("Action", $"Ran {(sender as Control)?.Tag}", string.Empty));
    }

    private void OpenUploadMenu()
    {
        // Below the button, where the finger that held it does not cover it.
        var menu = this.UploadButton.ContextMenu!;
        menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
        menu.Open(this.UploadButton);
        this.ViewModel.AddLog(new LogEntry("Action", "Opened the Upload menu", string.Empty));
    }

    private void OnCopyLogEntry(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: LogEntry entry })
        {
            this.CopyLogEntry(entry);
        }
    }

    private async void CopyLogEntry(LogEntry entry)
    {
        var text = string.IsNullOrEmpty(entry.Timing) ? $"{entry.Input}: {entry.Text}" : $"{entry.Input}: {entry.Text} ({entry.Timing})";
        this.ViewModel.AddLog(new LogEntry("Action", $"Copied {entry.Text}", string.Empty));
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(text);
        }
    }

    private void OnToolMenuClicked(object? sender, RoutedEventArgs e)
    {
        this.ViewModel.AddLog(new LogEntry("Action", $"Ran {(sender as MenuItem)?.Header}", string.Empty));
    }

    private void OnFavoriteClicked(object? sender, RoutedEventArgs e)
    {
        this.ViewModel.AddLog(new LogEntry("Action", $"Favorited {Describe(sender).Replace("Add to favorites (", string.Empty, StringComparison.Ordinal).TrimEnd(')')}", string.Empty));
    }

    private void OnFileCommand(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { DataContext: FileItem file, Header: string command })
        {
            return;
        }

        this.ViewModel.AddLog(new LogEntry("Action", $"Ran {command.TrimEnd('…')} on {file.Name}", string.Empty));
        var files = this.ViewModel.Files;
        switch (command)
        {
            case "Delete":
                files.Remove(file);
                break;
            case "Duplicate":
                files.Insert(files.IndexOf(file) + 1, file with { Name = $"Copy of {file.Name}", Modified = "Now" });
                break;
        }
    }
}
