// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackDemo.axaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

using System.Collections.Generic;
using System.Linq;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml;
using global::Avalonia.Media;
using Sundew.Xaml.Controls;

/// <summary>
/// A snapping page stack of pages of every kind it has to cope with: short ones, one taller than the window, and
/// one with a list of its own, which is where nested scroll chaining and the scroll limit feedback can be seen.
/// </summary>
public partial class PageStackDemo : Window
{
    private readonly PageStack? stack;
    private readonly ListBox? pageList;

    public PageStackDemo()
    {
        this.InitializeComponent();

        // Looked up by name rather than through the generated fields, as everything in this head is.
        this.stack = this.FindControl<PageStack>("Stack");
        this.pageList = this.FindControl<ListBox>("PageList");
        var pages = DemoPage.All();
        if (this.stack == null || this.pageList == null)
        {
            return;
        }

        this.stack.ItemsSource = pages;
        this.stack.ItemTemplate = new FuncDataTemplate<DemoPage>((page, _) => CreatePage(page));
        this.pageList.ItemsSource = pages.Select(page => page.Title).ToList();
        this.pageList.SelectedIndex = 0;

        // Kept in step both ways by hand rather than bound, since this head is compiled ahead of time.
        this.pageList.SelectionChanged += (_, _) =>
        {
            if (this.pageList.SelectedIndex >= 0)
            {
                this.stack.ActiveIndex = this.pageList.SelectedIndex;
            }
        };
        this.stack.PropertyChanged += (_, e) =>
        {
            if (e.Property == PageStack.ActiveIndexProperty)
            {
                this.pageList.SelectedIndex = this.stack.ActiveIndex;
            }
        };

        this.Toggle("ChainingToggle", isChecked => this.stack.IsNestedScrollChainingEnabled = isChecked);
        this.Toggle("FillToggle", isChecked => this.stack.FillViewport = isChecked);
        this.Toggle("AnimationToggle", isChecked => this.stack.IsAnimationEnabled = isChecked);

        var limitLabel = this.FindControl<TextBlock>("LimitLabel");
        var pushes = 0;
        this.stack.ScrollLimitReached += (_, e) =>
        {
            pushes++;
            if (limitLabel != null)
            {
                limitLabel.Text = $"at the {(e.Direction > 0 ? "end" : "start")} of the list ({pushes})";
            }
        };
    }

    private static Control CreatePage(DemoPage page)
    {
        var content = new StackPanel { Spacing = 12 };
        content.Children.Add(new TextBlock { Text = page.Title, FontSize = 22, FontWeight = FontWeight.SemiBold });
        content.Children.Add(new TextBlock { Text = page.Description, TextWrapping = TextWrapping.Wrap, Opacity = 0.8 });

        if (page.ListItems > 0)
        {
            // A list of its own: the wheel scrolls it first, and at its end either moves on to the next page or, with
            // chaining off, stops there and shows why on the list's scrollbar.
            content.Children.Add(new ListBox
            {
                Height = 320,
                ItemsSource = Enumerable.Range(1, page.ListItems).Select(i => $"Item {i}").ToList(),
            });
        }

        for (var i = 0; i < page.Paragraphs; i++)
        {
            content.Children.Add(new TextBlock { Text = DemoPage.Paragraph, TextWrapping = TextWrapping.Wrap });
        }

        content.Children.Add(new TextBox { PlaceholderText = "Tab or click here: the stack brings a focused field into view" });

        return new global::Avalonia.Controls.Border
        {
            Background = new SolidColorBrush(page.Tint),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(24),
            Child = content,
        };
    }

    private void Toggle(string name, System.Action<bool> apply)
    {
        if (this.FindControl<CheckBox>(name) is { } toggle)
        {
            toggle.IsCheckedChanged += (_, _) => apply(toggle.IsChecked == true);
        }
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private sealed record DemoPage(string Title, string Description, int Paragraphs, int ListItems, Color Tint)
    {
        public const string Paragraph =
            "Lorem ipsum dolor sit amet, consetetur sadipscing elitr, sed diam nonumy eirmod tempor invidunt ut labore et "
            + "dolore magna aliquyam erat, sed diam voluptua. At vero eos et accusam et justo duo dolores et ea rebum.";

        public static IReadOnlyList<DemoPage> All()
        {
            var tints = new[] { Color.FromRgb(232, 240, 254), Color.FromRgb(234, 246, 236), Color.FromRgb(253, 242, 226), Color.FromRgb(243, 236, 250) };
            return Enumerable.Range(1, 12).Select(i => i switch
            {
                4 => new DemoPage($"Page {i}: a list", "Scroll over the list, then on at its end.", 1, 60, tints[i % 4]),
                7 => new DemoPage($"Page {i}: taller than the window", "Scrolled through before the next page.", 18, 0, tints[i % 4]),
                _ => new DemoPage($"Page {i}", "One wheel notch, Page Down or a touchpad swipe moves one page.", 1 + (i % 3), 0, tints[i % 4]),
            }).ToList();
        }
    }
}
