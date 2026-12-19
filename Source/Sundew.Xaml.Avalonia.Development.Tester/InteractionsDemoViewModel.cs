// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionsDemoViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

using System.Collections.ObjectModel;
using global::Avalonia.Controls.Selection;

/// <summary>
/// The files and the interaction log the tester shows.
/// </summary>
public sealed class InteractionsDemoViewModel
{
    /// <summary>
    /// How many lines the log keeps.
    /// </summary>
    public const int MaxLogEntries = 40;

    public ObservableCollection<FileItem> Files { get; } =
    [
        new("Budget 2027.xlsx", "Spreadsheet", "X", "Today 09:12", "24 KB"),
        new("Board meeting notes.docx", "Document", "W", "Today 08:40", "48 KB"),
        new("Launch plan.pptx", "Presentation", "P", "Yesterday", "3.1 MB"),
        new("Logo final final.svg", "Vector image", "S", "Yesterday", "12 KB"),
        new("Customer interviews.md", "Markdown", "M", "Mon", "9 KB"),
        new("Invoice 1043.pdf", "PDF document", "A", "Mon", "220 KB"),
        new("Team photo.jpg", "Photo", "J", "Last week", "4.2 MB"),
        new("Roadmap.xlsx", "Spreadsheet", "X", "Last week", "31 KB"),
        new("Release checklist.docx", "Document", "W", "Nov 30", "18 KB"),
        new("Demo recording.mp4", "Video", "V", "Nov 28", "88 MB"),
        new("Pricing.xlsx", "Spreadsheet", "X", "Nov 21", "27 KB"),
        new("Style guide.pdf", "PDF document", "A", "Nov 14", "1.4 MB"),
    ];

    public ObservableCollection<LogEntry> Log { get; } = [];

    /// <summary>
    /// Gets the files selected.
    /// </summary>
    public SelectionModel<FileItem> Selection { get; } = new() { SingleSelect = false };

    /// <summary>
    /// Gets what a long swipe to the left runs on a file, as a full swipe trashes a message in a mail app.
    /// </summary>
    public FileCommand DeleteCommand => new(file =>
    {
        this.AddLog(new LogEntry("Action", $"Ran Delete on {file.Name}", string.Empty));
        this.Files.Remove(file);
    });

    /// <summary>
    /// Gets what a long swipe to the right runs on a file.
    /// </summary>
    public FileCommand FavoriteCommand => new(file => this.AddLog(new LogEntry("Action", $"Favorited {file.Name}", string.Empty)));

    /// <summary>
    /// Adds a line at the top of the log.
    /// </summary>
    /// <param name="entry">The line.</param>
    public void AddLog(LogEntry entry)
    {
        this.Log.Insert(0, entry);
        while (this.Log.Count > MaxLogEntries)
        {
            this.Log.RemoveAt(this.Log.Count - 1);
        }
    }
}
