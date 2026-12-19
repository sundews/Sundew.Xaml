// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionsDemo.axaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

using System;
using System.Linq;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Input.Platform;
using global::Avalonia.Interactivity;
using global::Avalonia.Markup.Xaml;
using global::Avalonia.VisualTree;
using Sundew.Xaml.Interactions;

public partial class InteractionsDemo : UserControl
{
    /// <summary>
    /// The width below which the log goes under the list, as on a phone.
    /// </summary>
    public const double NarrowWidth = 760;

    private PointerType lastPointerType = PointerType.Mouse;
    private FileItem? pressedIcon;
    private bool menuOpenedByPress;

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

        // Selecting several without a long press, which has the tooltip in the unified mode and the menu in the platform
        // mode: a tap on a file's icon, or Select in its menu.
        this.FileList.AddHandler(PointerPressedEvent, this.OnFileListPointerPressed, RoutingStrategies.Tunnel);
        this.FileList.AddHandler(PointerReleasedEvent, this.OnFileListPointerReleased, RoutingStrategies.Tunnel);
        this.FileList.AddHandler(TappedEvent, this.OnFileListTapped, RoutingStrategies.Bubble, handledEventsToo: true);
        this.FileList.AddHandler(ContextRequestedEvent, this.OnFileListContextRequested, RoutingStrategies.Bubble, handledEventsToo: true);
        this.FileList.AddHandler(KeyDownEvent, this.OnFileListKeyDown, RoutingStrategies.Tunnel);
        this.AddHandler(KeyDownEvent, this.OnKeyDown, RoutingStrategies.Bubble);
        this.ViewModel.Selection.SelectionChanged += (_, _) =>
        {
            if (this.ViewModel.Selection.Count == 0)
            {
                this.IsSelecting = false;
            }
        };
    }

    public InteractionsDemoViewModel ViewModel { get; } = new();

    /// <summary>
    /// Gets what holding a line of the log runs: it copies the line, as holding a message does in a chat app.
    /// </summary>
    public ICommand CopyLogEntryCommand => new DelegateCommand<LogEntry>(this.CopyLogEntry);

    /// <summary>
    /// Gets a value indicating whether several files are being selected, where a tap adds or removes a file rather than
    /// selecting it alone. It starts with a tap on a file's icon or Select in its menu, and ends when no file is left
    /// selected or Escape is pressed.
    /// </summary>
    public bool IsSelecting
    {
        get
        {
            return this.FileList.SelectionMode.HasFlag(SelectionMode.Toggle);
        }

        private set
        {
            this.FileList.SelectionMode = value ? SelectionMode.Multiple | SelectionMode.Toggle : SelectionMode.Multiple;
            this.FileList.Classes.Set("selecting", value);
        }
    }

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
            ? "Swipe a file past the stop to act on it: left deletes, right adds it to favorites. Hold upload for its menu, or a log line to copy it. Tap a file's icon to select several."
            : "As the platform has it: hold for the menu, and no tooltips for touch. A long swipe still deletes or favorites. Tap a file's icon to select several.";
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

    private static FileItem? FileOfGlyph(object? source)
    {
        return (source as Visual)?.GetSelfAndVisualAncestors().OfType<Border>().FirstOrDefault(x => x.Classes.Contains("glyph"))?.DataContext as FileItem;
    }

    private void OnAnyPointer(object? sender, PointerEventArgs e)
    {
        this.lastPointerType = e.Pointer.Type;
    }

    private void OnFileListPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // A press on an icon is kept from the list, which selects its file alone, a mouse on the press and a finger or a
        // pen on the release. Whether it was a tap is known when it ends: a hold shows the icon's tooltip, or the menu in
        // the platform mode, and a swipe opens the menu, and none of them selects. While selecting, the list adds or
        // removes the file itself, as for a tap anywhere else on it.
        this.pressedIcon = null;
        this.menuOpenedByPress = false;
        if (!this.IsSelecting && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && FileOfGlyph(e.Source) is { } file)
        {
            this.pressedIcon = file;
            e.Handled = true;
        }
    }

    private void OnFileListPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        // While selecting, the release of a long press that opened a file's menu, in the platform mode, is no tap either:
        // the list would add or remove the file the menu is for.
        if (this.pressedIcon is not null || (this.menuOpenedByPress && this.IsSelecting))
        {
            e.Handled = true;
        }

        this.menuOpenedByPress = false;
    }

    private void OnFileListContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        this.menuOpenedByPress = true;
    }

    private void OnFileListKeyDown(object? sender, KeyEventArgs e)
    {
        // While selecting, the arrows move between files without adding or removing them, which the list would do for each
        // file it passes; Space adds or removes the file that has focus.
        if (!this.IsSelecting || e.KeyModifiers != KeyModifiers.None)
        {
            return;
        }

        var focused = (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual)?.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault();
        var current = focused is null ? -1 : this.FileList.IndexFromContainer(focused);
        var last = this.ViewModel.Files.Count - 1;
        var target = e.Key switch
        {
            Key.Down => Math.Min(current + 1, last),
            Key.Up => Math.Max(current - 1, 0),
            Key.Home => 0,
            Key.End => last,
            _ => -2,
        };
        if (target == -2)
        {
            return;
        }

        e.Handled = true;
        this.FocusFile(target);
    }

    private void OnFileListTapped(object? sender, TappedEventArgs e)
    {
        // Decided by the press: a tap that let go of the last selected file has ended selecting, and does not start it again.
        var file = this.pressedIcon;
        this.pressedIcon = null;
        if (file is null || !ReferenceEquals(FileOfGlyph(e.Source), file))
        {
            return;
        }

        this.StartSelecting(file);
        var input = this.lastPointerType switch
        {
            PointerType.Pen => "Pen · tap",
            PointerType.Touch => "Touch · tap",
            _ => "Mouse · click",
        };
        this.ViewModel.AddLog(new LogEntry(input, $"Select: {file.Name}", string.Empty));
        e.Handled = true;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        // Escape in the search box is the search box's.
        if (e.Key == Key.Escape && this.IsSelecting && e.Source is not TextBox && (e.Source as Visual)?.FindAncestorOfType<TextBox>() is null)
        {
            this.ViewModel.Selection.Clear();
            e.Handled = true;
        }
    }

    private void StartSelecting(FileItem file)
    {
        this.IsSelecting = true;
        var index = this.ViewModel.Files.IndexOf(file);
        if (index >= 0)
        {
            this.ViewModel.Selection.Select(index);

            // The press that started it was kept from the list, so the file is given focus here, for Space and Escape.
            this.FocusFile(index);
        }
    }

    private void FocusFile(int index)
    {
        if (index < 0)
        {
            return;
        }

        this.FileList.ScrollIntoView(index);
        this.FileList.ContainerFromIndex(index)?.Focus(NavigationMethod.Pointer);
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
            case "Select":
                this.StartSelecting(file);
                break;
            case "Delete":
                files.Remove(file);
                break;
            case "Duplicate":
                files.Insert(files.IndexOf(file) + 1, file with { Name = $"Copy of {file.Name}", Modified = "Now" });
                break;
        }
    }
}
