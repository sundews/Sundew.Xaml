// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MainView.axaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

using global::Avalonia;
using global::Avalonia.Controls;
using Sundew.Xaml.Development;
using global::Avalonia.Markup.Xaml;
using Sundew.Xaml.Avalonia.Development.Tester.Navigation;

public partial class MainView : UserControl
{
    public MainView()
    {
        this.InitializeComponent();

        // Looked up by name rather than through the generated field. This view declares InitializeComponent
        // itself, which leaves the generated one, and with it the assigning of the x:Name fields, out of the
        // build: the field is there to compile against but nothing ever sets it.
        this.OverlayToggle = this.FindControl<CheckBox>("SubtitleOverlayToggle");
        this.FullWindowOpener = this.FindControl<Button>("FullWindowButton");
        this.PageStackOpener = this.FindControl<Button>("PageStackButton");
        this.OpenInteractions = () => this.ShowInPlace(new InteractionsDemo());
        this.OpenNavigation = () => this.ShowInPlace(new NavigationDemo());
        var interactionsButton = this.FindControl<Button>("InteractionsButton");
        if (interactionsButton != null)
        {
            interactionsButton.Click += (_, _) => this.OpenInteractions();
        }

        if (this.FindControl<Button>("NavigationButton") is { } navigationButton)
        {
            navigationButton.Click += (_, _) => this.OpenNavigation();
        }

        var runtimeLabel = this.FindControl<TextBlock>("RuntimeLabel");
        if (runtimeLabel != null)
        {
            runtimeLabel.Text = RuntimeName;
            this.Loaded += (_, _) =>
            {
                StartupClock.Loaded();
                runtimeLabel.Text = RuntimeName + " · " + StartupClock.Describe();
            };
        }
    }

    /// <summary>
    /// Gets the toggle that asks for the subtitle overlay, which only a head with windows can answer.
    /// </summary>
    internal CheckBox? OverlayToggle { get; }

    /// <summary>
    /// Gets the button that asks for the full window, which only a head with windows can answer.
    /// </summary>
    internal Button? FullWindowOpener { get; }

    /// <summary>
    /// Gets the button that opens the page stack demo, which is a window of its own.
    /// </summary>
    internal Button? PageStackOpener { get; }

    /// <summary>
    /// Gets or sets what the interactions button does: shows the demo in place of the examples, which a head with
    /// windows replaces with a window of its own.
    /// </summary>
    internal Action OpenInteractions { get; set; }

    /// <summary>
    /// Gets or sets what the navigation button does, in the same way as <see cref="OpenInteractions"/>.
    /// </summary>
    internal Action OpenNavigation { get; set; }

    /// <summary>
    /// Gets how this head is running. NativeAOT is the one case where the runtime cannot compile code as it goes, which
    /// is what tells it apart from a JIT run of the very same build. A browser head is neither: it is called out by
    /// name rather than reported as ahead of time, which it is not.
    /// </summary>
    /// <remarks>
    /// Asked by where the core library came from, because the two obvious questions both lie here. A project
    /// that can be published ahead of time has RuntimeFeature.IsDynamicCodeSupported turned off in the runtime
    /// configuration of its ordinary build as well, and IsDynamicCodeCompiled follows it, so both report a plain
    /// build as native while it runs under the just in time compiler. A head compiled ahead of time has no
    /// assembly files to have come from, so the core library has no location; one running on the runtime does.
    /// A head published as a single file would answer the same way without being native, which none of these are.
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(
        "SingleFile",
        "IL3000:Avoid accessing Assembly file path when publishing as a single file",
        Justification = "The empty location is what is being asked about, so the warning is the answer.")]
    private static string RuntimeName
    {
        get
        {
            if (OperatingSystem.IsBrowser())
            {
                return "wasm";
            }

            return typeof(object).Assembly.Location.Length == 0 ? "Native AOT" : "JIT";
        }
    }

    /// <summary>
    /// Shows a demo where the examples were, with a way back, for a head that has a single view.
    /// </summary>
    /// <param name="demo">The demo.</param>
    private void ShowInPlace(Control demo)
    {
        var examples = this.Content;
        var back = new Button { Content = "Back", Margin = new Thickness(4), Padding = new Thickness(8, 2) };
        DockPanel.SetDock(back, Dock.Top);
        var page = new DockPanel();
        page.Children.Add(back);
        page.Children.Add(demo);
        back.Click += (_, _) => this.Content = examples;
        this.Content = page;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
