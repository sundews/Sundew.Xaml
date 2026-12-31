# Sundew.Xaml

## Controls:
* Border - A custom four-sided border, allowing more control over corner transitions.
  (WPF, Avalonia, WinUI, Uno, MAUI)
* PageStack - A snapping page stack: pages in one vertical scroller that always come to rest with a page at the top,
  with only the pages near the active one realized, and visible feedback when a scroller inside a page is at its end.
  (WPF, Avalonia, WinUI, Uno)

### Examples:
![Examples](Source/Resources/Examples.png)


### Known issues/Todo:
* A corner radius between nothing and the thickness of the thicker of the two sides meeting it is drawn at that
  thickness. A radius of 0 is square and mitred, and a radius over the thickness is drawn as asked, but the range
  in between cannot be: the inner boundary would have to leave the inner rectangle and bulge into the thicker side.
* Performance optimizations
* The Avalonia tester’s `--render` writes a blank image. It renders the view detached from a top level, which
  leaves it unstyled and undrawn. The Avalonia captures in the table below were taken another way.

### How the drawing is shared:
The WinUI, Uno and MAUI libraries paint from one set of source files under `Source/Shared`. `BorderRenderer`
holds the whole of how a border is painted, `IBorderDrawingSession` is the handful of fills a backend has to
provide, and `Paint`, `PaintStop`, `PaintColor` and `CornerBlend` are what it paints with. None of them knows
about XAML or about any one graphics library, so the Skia session is shared too, and only `BrushResolver`, which
turns one framework’s brushes into a `Paint`, is written per framework.

Colours cross that seam as `PaintColor` rather than any framework’s own type, which is what lets the same files
serve `Windows.UI.Color` on WinUI and Uno and the float channels of `Microsoft.Maui.Graphics.Color` on MAUI.

### WinUI and Uno notes:
* One package, `Sundew.Xaml.Controls.WinUI`, serves both WinUI 3 and every Uno target, because Uno implements the
  same `Microsoft.UI.Xaml` API. It cross targets `net11.0-windows10.0.19041.0` and `net10.0-windows10.0.19041.0`,
  which are WinUI 3 proper and also the Windows head of an Uno app, and `net11.0` and `net10.0`, which are every
  other Uno target. Uno 7 publishes net10 and net11 assets only, which is as far down as the Uno targets reach.
* Neither WinUI nor Uno lets a control paint itself the way WPF and Avalonia do, so the border is a `Panel` holding a
  drawing surface behind a plain `Border` that carries the content. The surface is the only part that differs:
  Win2D on Windows, Skia (`SKCanvasElement`) everywhere else. Both run the same `Border` over `IBorderDrawingSession`,
  and `BorderRenderer` holds the whole of how a border is painted, free of XAML and of any one graphics library.
  A further backend is a matter of implementing `IBorderDrawingSession` and nothing else.
* WinUI only lets `Clip` be a rectangle, so the rounded part of `ClipContentToCornerRadius` is left to the corner
  radius of the plain border holding the content, which both WinUI and Uno clip to natively.
* Neither WinUI nor Uno honours a `TypeConverter`, on the type or on the property, so `Stops`, `CornerStops` and
  `SideBrushes` carry `CreateFromString` as well, which both do honour. The attribute only exists where WinUI or Uno
  is referenced, so `Stops` and `CornerStops` live in `Source/Shared` and each platform library compiles its own
  copy. Sharing them as an assembly instead would put the same type name in two assemblies of one reference graph,
  which neither XAML compiler can resolve.
* `Background` deliberately hides `Panel.Background`, which a panel would otherwise paint as a plain rectangle with
  square corners behind the rounded border.
* WinUI has no `LayoutTransform` and its brushes have no `RelativeTransform`, so the tester sheet zooms with a render
  transform and its one rotated background gradient runs straight across instead.

### MAUI notes:
* One backend serves every MAUI target. MAUI offers a Skia canvas on all of them, Windows included, so unlike
  the WinUI and Uno library there is nothing to switch on: `SKCanvasView` is the surface everywhere. Win2D would
  work on the Windows target, since that target is WinUI 3, but it would buy little, because Win2D and Skia
  already agree to 0.65% of pixels, and it would cost a handler for one target alone. The seam is kept all the
  same: a Win2D surface would be an `IBorderSurface` and a drawing session, and nothing else would change.
* The border paints its own `Fill` rather than the inherited `Background`. MAUI paints a `VisualElement`
  background itself, as a plain rectangle behind the whole control, which would show square corners outside the
  rounded border. `Padding` is likewise `ContentPadding`, because a MAUI `Layout` already has a `Padding` and it
  would inset the drawing surface along with the content.
* MAUI clips to any shape, so `ClipContentToCornerRadius` is a rounded clip stated directly, where WinUI has to
  leave the rounded part to the corner radius of a plain border holding the content.
* The border is told the device pixel scale by its own surface, which reads it off the canvas it has just been
  handed, rather than from the display. WinUI takes it from the `XamlRoot`, but MAUI has no equivalent that is
  reliable from inside a control, and the canvas knows it exactly, rounding included.
* A MAUI corner radius is ordered top left, top right, bottom left, bottom right, where WinUI goes round the
  other way, so the inner radius the content is clipped to is reordered on the way out of the calculator.

### Page stack notes:
* A page stack shows a list of pages one under the other in a single scroller. One wheel notch or Page Down
  moves one page, and every scroll, a touch pan or a thumb drag included, comes to rest with a page edge at the top. A page taller than the
  viewport is scrolled through in steps before the stack moves on, so nothing on it is skipped. `ActiveIndex`
  follows the scrolling, and setting it scrolls.
* Only the pages within `RealizationRadius` of the active page, and the pages in the viewport, have controls;
  `PageRealized` and `PageUnrealized` say when. A radius at least as large as the number of pages realizes every
  page; `int.MaxValue` works too. With `KeepPagesRealized` on, pages are still realized as they come within reach,
  but keep their controls once they have them, so their state survives scrolling away. Heights of pages that were
  never realized are estimated, and the view is kept anchored when the estimates are corrected.
* A scroller inside a page gets the wheel first. With `IsNestedScrollChainingEnabled` on, the wheel passes on to
  the stack once that scroller is at its end. With it off, the wheel stops there, and so that the stop does not look
  like a broken wheel the inner scrollbar shows why: it is shown, its end lights up in the accent color
  (`ScrollLimitColor`), and its thumb squashes against that end, more with each push. Scrolling the other way
  clears it at once. `IsAnimationEnabled="False"` keeps the glow and drops the squash, `ScrollLimitFeedback="None"`
  drops both, and `ScrollLimitReached` is raised either way. A control in a page that uses the wheel without a scroll
  viewer, a data grid or a spinner say, keeps it while it uses it.
* All of the behavior lives in `PageStackController` in `Sundew.Xaml.Controls.Primitives`, which knows no UI
  framework. Each platform's `PageStack` implements `IPageStackHost`: a scroll viewer to move, a panel that lays the
  pages out, a frame callback and a timer. The controller is tested on its own against a fake host.
* `IPageStackHost.ScrollTo` returns where the scroll viewer is, or will be, because WPF applies an offset at its
  next layout pass and WinUI and Uno apply `ChangeView` asynchronously. WinUI and Uno keep a ledger of the offsets
  asked for and not yet reported, so that the stack's own scrolling is never taken for the user's.
* Platform differences: WPF has no per-scroller chaining switch, so the opt-out is the attached
  `PageStack.IsScrollChainingEnabled`, which WinUI and Uno honor too. On WinUI and Uno `ActiveIndex` has to be bound
  with `Mode=TwoWay`, as WinUI has no default binding mode. Touch pans, and on WinUI precision touchpad pans too, are
  passed on by the nested scroll viewer itself, so the chaining switch and the limit feedback apply to the mouse wheel,
  and on Uno to a touchpad, which sends wheel events there.

### Tester launcher:
`Sundew.Xaml.Development.Launcher` starts the testers side by side, which is how the border is compared across
platforms without building and running five things by hand. It is a WinUI app in the Fluent style, so Windows
only, and it covers the heads that can be seen from Windows: the five desktop testers, the three Android ones,
and the two browser ones, and it can start all of them in one go.

* It references none of the testers. It starts each through the dotnet CLI instead, so the launcher itself builds
  and runs on an agent that has none of the android, iOS or wasm workloads the testers need.
* Closing the launcher closes everything it started. Each tester is put in a Windows job created with
  `JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE`, which matters because a tester is started through `dotnet run` and so the
  window that appears is a grandchild: killing the process that was started would leave the tester behind.
  Windows closes a job when the last handle to it goes, including when the launcher dies for any other reason, so
  this holds even if the launcher is killed outright.
* An Android tester is not a child process at all, since it runs on the device, so it is stopped with
  `adb shell am force-stop` instead. An emulator the launcher started is in the job and goes down with it; one
  that was already running is left alone.
* Android heads are deployed with `-t:Run` rather than by installing the APK, because a debug build keeps its
  assemblies beside the app rather than in the package.
* Comparing the Android testers means running them at once, which means a device each. The emulator chosen at the
  top is the default, and more instances of it are started as more are needed. A virtual device only starts
  once, because the running instance locks it, so they are all started with `-read-only`, which is what makes
  three testers on one AVD possible without an AVD per tester. All of them, not merely the ones after the
  first: the emulator refuses a second instance unless every instance of that device was started that way.
* Each Android tester also has a selector of its own, so it can be put on a particular emulator rather than the
  default. An attached device already running the wanted one is used before another is started. The virtual
  devices are listed tablets first, those being what the sheets are meant to be compared on.
* Each Android tester is given an emulator of its own, started for it, rather than sharing one that happens
  to be attached, because the three of them are meant to be seen side by side. They ask at the same time, so
  the choosing, and the reserving of the port the next emulator will take, happens under a lock. Only the
  waiting, which is however long an emulator takes to boot, is left outside it, so that the three come up
  together rather than one after another.
* A tester is only up once its own process exists, so the list watches for that rather than calling it running
  the moment the build starts: `dotnet run` keeps running for as long as the tester does, and says nothing in
  between. A browser head says instead which url it is serving on.
* Neither browser head opens anything of its own. They serve a page and print where, so the launcher watches
  for that url and opens it, in a window of its own rather than a tab of whatever browser is already running:
  a tab belongs to a process the launcher does not own, and so could be neither laid out beside the other
  testers nor closed with them. The window is asked for with app mode and a profile of its own, that profile
  being what keeps it a process apart.
* A browser hands over to a process of its own and exits, so the one that was started says nothing about the
  window that appeared. Job membership is inherited, so the launcher asks the job what is in it, which is both
  how the window is found to tile it and why closing the launcher closes it.
* The subtitle overlay the WPF tester used to always show is now a box in the tester itself, unticked, which
  shows and hides the overlay as it is tried. It is a window of its own, always on top, which is the point of
  it and a nuisance when the border is what is being looked at.
* Launching builds nothing. The solution has normally just been built, and `dotnet run` is told `--no-build`,
  so starting the five desktop testers takes about ten seconds rather than minutes. Build solution first, which
  is off, builds it once beforehand for when that is not so: started one at a time, each tester would build the
  libraries they all share again, and several of them would build the same project at once for different heads.
  The Android heads are the exception, `-t:Run` being deploy and build together with no separating them, though
  it has nothing to do when nothing has changed.
* It then waits until everything it started is up before laying the windows out. Tiling as they appeared put
  the first few across the whole screen and left the rest to open wherever they liked.
* Everything written is kept in `%TEMP%/sundew-xaml-launcher.log`, through a lock: each tester writes from a
  thread of its own, and appending from all of them as they came was asking the file to be opened while it
  was already open.
* Tile windows lays every tester window out in a grid across the work area and raises each one as it is placed,
  so that none of them is left behind something else. The windows are found by the process they belong to rather
  than by anything the launcher holds onto, because a tester started through the dotnet CLI is a grandchild, and
  an emulator window belongs to a process of the Android SDK itself.
* The grid is the one whose cells come closest to the shape of a sheet, not the square one. Squaring the count
  up is wrong on a wide screen: sixteen cells across 5120x2100 are 1280 by 525, so every tester showed a third
  of its sheet while a quarter of the screen stayed empty. Ten windows on that screen are laid out five by two
  instead, at 1024 by 1050 each, which is a whole sheet apiece.
* Only the windows that would show up in Alt-Tab are tiled. The emulator's toolbar is a window of its own that
  follows the emulator about, and tiling it as though it were a tester is what took up the cells the testers
  then had to overlap. It is not tiled, but the width it takes alongside the emulator is, so that the two of
  them together fill one cell.
* The testers are laid out in the order they are listed, then the emulators, then the browsers, rather than in
  the z-order Windows hands back, so that the same tester lands in the same cell on every run and two runs can
  be compared. A window that will not take the size asked of it, as an emulator will not because it keeps the
  device's aspect, is centred in its cell rather than left hugging a corner of it. That is a pass of its own,
  after a pause: measured straight away an emulator reports the size it was told to be, not the one it takes,
  and so was left at the top of its cell with a quarter of the cell empty beneath it.
* The window queue is held onto rather than read off the window when it is needed, because reading it from a
  worker thread throws, and a throw inside a task nothing awaits goes nowhere: the tiling simply did not happen
  and said nothing about why.
* `--launch-all` starts everything without waiting for the button, which is both a convenience and the only way
  to exercise that path without a hand on the mouse. An unhandled exception is written to
  `%TEMP%/sundew-xaml-launcher.log`, a launcher that simply vanishes being no help at all.
* Beside that name each sheet says how it is running: Native AOT, JIT or wasm. It is read from the runtime
  rather than set when built, because the same build runs either way: a head started through the CLI runs under
  the JIT whatever its project says about publishing, and the label would be a lie if it came from a constant.
* NativeAOT is set on the WinUI, Uno desktop and Avalonia desktop heads, which are the ones that support it. WPF
  has none, MAUI has it on iOS and Mac Catalyst only, and the Android and browser heads compile ahead of time in
  quite different senses that are not this one. It is set in each head rather than passed on the command line,
  where it would reach every referenced project including the netstandard2.0 primitives, which cannot be compiled
  ahead of time at all.
* Publishing a head needs its sibling heads switched off, `-p:SundewUnoAllHeads=false` and the Avalonia one
  likewise: restore applies `-r win-x64` to every target framework in the project, and asking for a win-x64 Mono
  runtime pack for the Android and browser heads fails, there being no such thing.
* The link step wants `vswhere.exe` on the PATH, which it is not by default even where Visual Studio is
  installed. A developer command prompt has it; otherwise add the installer directory. What is written when it
  cannot be found goes into the same output the path to the linker is then read out of, so the link is attempted
  with that complaint in front of it and fails with it quoted back. The launcher puts the installer directory on
  the PATH of the publish it runs itself, so it does not depend on where it was started from.
* The launcher runs the published native binary for those heads, and publishes one first when there is none or
  when the one there is older than the last build: the publish is the only thing such a head is missing, and
  running whatever happened to be published last is no way to look at a change just made. The tester starts once
  the publish has finished, the way an Android head is installed once its own publish has. Starting a head
  through the CLI instead runs the same build under the JIT, which is what happens when the publish fails, and
  the sheet then says so.
* Each tester names itself in its own sheet, next to the zoom, because on a phone or a tablet there is no window
  title to say which one is being looked at.

### Development testers:
* `Sundew.Xaml.Wpf.Development.Tester`, `Sundew.Xaml.Avalonia.Development.Tester`,
  `Sundew.Xaml.Uno.Development.Tester` and `Sundew.Xaml.Maui.Development.Tester` are all in the solution. WinUI has
  no AnyCPU platform, so the solution maps its own Any CPU onto that project's x64.
* Every tester with a window to hand out has a `Full window` button beside the subtitle overlay toggle. It
  opens a window drawing its own caption and the buttons in it, with a picker for the backdrop and a label saying
  which one is actually in effect, that being the only way to tell what a system will really give. Beside it is a
  tint slider, which fades the window's own background in over the backdrop: how much of one shows through the
  other is not the same from framework to framework, and this is how the difference is looked at. The WinUI one
  also has the toggle for keeping the backdrop drawn while the window is behind another, which is the one place
  the option exists. The WPF and
  WinUI ones draw the caption buttons as the system's own glyphs; the Avalonia and Uno ones say them in words,
  those heads also running where no icon font can be taken for granted.
* The Uno tester also opens the full window on its own with `--full-window`, which is how the window is looked at
  without the sheet around it.
* The Uno tester is one Uno single project with four heads: `net11.0-desktop`, `net11.0-android`, `net11.0-ios` and
  `net11.0-browserwasm`. The last three need the android, ios and wasm-tools workloads, which a plain build agent
  does not have, so the main CI job passes `-p:SundewUnoAllHeads=false` and builds the desktop head alone. Build
  one head with `dotnet build Source/Sundew.Xaml.Uno.Development.Tester -f net11.0-android`.
* Running the Android head needs one Android SDK that has both the platform the build compiles against and a system
  image for the emulator to boot. Where Visual Studio and Android Studio have each installed their own, neither has
  both, and the AVD only resolves its image under the SDK it was created in. Point `ANDROID_HOME` and
  `ANDROID_SDK_ROOT` at that one and add the missing platform to it:
  `sdkmanager --sdk_root=<that sdk> "platforms;android-37.0" "build-tools;37.0.0"`. Every Android head is on net11
  and so compiles against API 37, which is also why they ask for a minimum of API 24: net11.0-android deploys no
  lower.
* The Avalonia tester has four heads in one project: `net11.0`, `net11.0-android`, `net11.0-ios` and
  `net10.0-browser`. The browser head is the one thing in the repository left on net10: Avalonia draws through
  SkiaSharp 3, whose WebAssembly native assets are built for Emscripten 3.1.56 and nothing newer, while .NET 11
  links with Emscripten 6.0.2, and the link then fails on `saveSetjmp` and `testSetjmp`. SkiaSharp 4 does ship a
  6.0.2 build, so that head moves up when Avalonia moves to it.
  The last three need the android, ios and wasm-tools workloads, so the main CI job passes
  `-p:SundewAvaloniaAllHeads=false` there too. The control library itself needed no change for any of them: it
  uses only core Avalonia drawing, so the Skia renderer Avalonia uses off the desktop draws it the same way.
* The browser head needs three things beyond its target framework. Without `RuntimeIdentifier` set to
  `browser-wasm` it still compiles, and still reports success, but produces plain assemblies and no app bundle
  at all. `WasmMainJSPath` deploys `wwwroot/main.js`, while `index.html` only comes along because
  `WasmExtraFilesToDeploy` names it. And `dotnet run`, which is also what F5 starts, hands the bundle to
  WasmAppHost, which refuses it with "no perHostConfigs found" unless a runtimeconfig template declares a
  browser host; `UserRuntimeConfig` points at the one under `Platforms/Browser` so the other heads keep theirs.
* Start the browser head with `dotnet run -f net10.0-browser`, or from Visual Studio by picking that framework
  in the debug dropdown and pressing F5. Either way WasmAppHost serves the bundle and prints the URL it is on.
* Each head brings its own entry point under `Platforms`, and `Program.cs` at the project root belongs to the
  desktop head alone, which is why every other head removes it. `App` itself is shared: the desktop head gets a
  window, and Android, iOS and the browser get the very same `MainView` as a single view.
* The MAUI tester is one MAUI single project with four heads: `net11.0-android`, `net11.0-ios`,
  `net11.0-maccatalyst` and `net11.0-windows10.0.19041.0`. CI passes `-p:SundewMauiAllHeads=false` to build the
  Windows head alone. The control library has no such switch, because a package has to carry every framework it
  supports, which is why the main CI job installs the MAUI workloads before it can build the solution at all.
* A second CI job, `heads`, installs the android, wasm-tools and maui workloads and builds the Uno Android and
  WebAssembly heads, the Avalonia Android and browser heads and the MAUI Android head. It runs on main and
  release only, because
  installing those workloads costs a few minutes, and it packs and publishes nothing: `-p:SppDisable=true` keeps
  Sundew.Packaging.Publish out of it, so the job only answers whether the heads still compile. Both iOS heads are
  left out. They do compile on Windows, but only as far as their managed assemblies, with no app bundle; that
  needs Xcode, so a runnable iOS build would take a macOS job of its own.
* The MAUI tester shows the sheet with its content, so that hosting content in the border is exercised too, but it
  has no `ComparisonView` and no `--render` mode yet, so MAUI is not part of the pixel comparison below.
* MAUI has no layout transform, and `Scale` is no substitute. A border draws into a canvas sized to its layout, so
  scaling only magnifies that bitmap: straight edges stay hard, because the magnification does not interpolate,
  but the corner arcs come out in visible blocks while the text beside them, which Android rasterises again under
  the transform, stays smooth. The zoom therefore scales the sheet itself, in the code behind, multiplying every
  size, thickness, radius and font it was designed with, so that each border is laid out larger and draws itself
  again at that size. Wrapping the sheet in a layout transform of our own does not help, because the drawing
  would still be a `Scale`; Avalonia gets away with exactly that only because it composites vectors rather than a
  bitmap per border.
* Measuring this needs a curved edge. A straight one looks the same either way, since the magnification does not
  interpolate, and an edge sharpness figure is if anything higher for the magnified one, blocks being abrupt. The
  corner arc is where the difference shows.
* The sheet grows to the width of the viewport instead of staying at the 900 the other testers fix it at, which on
  a tablet would leave a third of the screen empty. 900 is kept as a floor, so a narrower screen scrolls instead of
  squeezing. This is the one place the MAUI sheet deliberately does not lay out like the others.
* The slider is wired in the code behind rather than bound in XAML. An `x:Reference` binding to it compiles, and
  throws nothing at runtime, but leaves the whole page blank under the source generated XAML inflator the project
  uses, which is worth knowing before reaching for one elsewhere.
* On Android the slider is padded clear of the top of the screen. MAUI draws edge to edge there, so it would
  otherwise sit under the status bar, and the top of the screen is reserved for the system gestures, which take
  the touches before the app sees them.
* Each tester shows the same sheet of examples. `ComparisonView` is that sheet with the content left out, which is
  what the platforms are compared on: text rasterises differently everywhere and would drown out the border.
* The WinUI and Uno testers take `--render <file>` and write that sheet to a PNG. They have to, because a border
  draws onto a canvas the compositor owns and neither a screen grab nor `RenderTargetBitmap` can read it back; the
  render mode asks each border to draw itself onto a surface of its own, through the very same code. It pins the
  device pixel scale rather than taking it from the display, so a captured sheet is the same wherever it was taken,
  and it records where each border was found, because two sheets are only comparable if the borders line up.

### How closely the platforms agree:
Rendering that sheet with geometry rounded at scale 1, out of 675,000 pixels:

| | differing at all | by more than 32 of 255 |
| --- | --- | --- |
| WPF against WinUI | 0.69% | **none at all** |
| WinUI against Uno | 1.61% | 0.38% |

The WinUI and Uno residual is not rendering. Twelve of the seventeen borders land at identical positions on both,
and every one of those twelve agrees to within 0.007% of pixels above 32. The other five are placed a little under
half a pixel apart, because Uno rounds some layout to the pixel grid of the display even where
`UseLayoutRounding` is off, and every differing pixel is along the edges of those five.

### Avalonia notes:
* `Border` derives from `Decorator` rather than from Avalonia's own `Border`, because the latter seals its rendering.
  `Background`, `BorderThickness` and `CornerRadius` are registered with `AddOwner`, so they are the very same
  `AvaloniaProperty` instances and existing styles and theme resources still apply.
* Avalonia has no `GuidelineSet`, so the guidelines the calculator produces are only used by WPF. Avalonia gets the
  same crisp edges a different way: the border measures its own scale and position all the way to the `TopLevel`, so
  that it rounds against the scale it is actually drawn at rather than `RenderScaling` alone, and nudges itself by up
  to half a device pixel so that its edges land on pixel boundaries. This matters under anything that scales the
  border from above, a zoom through a `LayoutTransformControl` say, which is applied after the border has drawn
  itself and would otherwise leave every edge half covering a pixel. A rotated or skewed border has no pixel grid to
  line up with and is left alone.
* A see through corner is drawn under an opacity mask rather than `PushOpacity`, because that one multiplies each
  slice of the swept blend on its own instead of compositing the corner as a whole, which shows the slices.
* The zoom is bound in XAML, straight onto the `ScaleTransform` of the `LayoutTransformControl`, with
  `{Binding #ZoomSlider.Value}`. An `ElementName` binding cannot reach a transform, which is not in the name scope
  it resolves through, but the `#name` form of a compiled binding is resolved against the XAML itself and can.
  The MAUI tester cannot do the same: its equivalent, `x:Reference`, compiles and throws nothing but leaves the
  page blank, so its slider is wired in the code behind.
* The desktop head is compiled ahead of time, and every class with XAML of its own loads it through a method
  called `InitializeComponent`. That name is not a convention here: the XAML compiler rewrites the body of a
  method with it into a direct call to what it compiled, and a call written anywhere else, in an override of
  `Application.Initialize` say, is left as it reads and looks the compiled XAML up by name at runtime. A head
  compiled ahead of time has nothing left to find that way, and starts only as far as saying it has no
  precompiled XAML.
* WPF clips a child to the space it was arranged into whenever the child wanted more, so content that does not fit is
  cut off at the border. Avalonia has no such layout clip, so the border applies the same thing itself and content
  that overflows is cut off on both platforms rather than being drawn over the border and beyond it.
  `ClipContentToCornerRadius` then decides whether that clip follows the corners or is the plain content rectangle.

## Interactions (Avalonia):
Touch and pen ask for the context menus and tooltips an application already has, the way the mouse does: a sideways
swipe opens the context menu as a right click does, and a finger held still shows the tooltip as hovering does. Set
once on a window or a view, nothing below it declares anything for touch. In `Sundew.Xaml.Interactions.Avalonia`,
on the `http://sundew.dev/xaml` namespace, with the recognition itself in `Sundew.Xaml.Interactions.Primitives`.
* Interactions.Mode - `Unified` maps touch and pen as described; `Platform` keeps the platform's own long press for
  the menu, and touch shows no tooltips.
* Interactions.SwipeLeftCommand and SwipeRightCommand - An action a long swipe runs, past the stop where a short
  swipe opens the menu, as mail apps delete or archive.
* Interactions.HoldCommand - An action of an element's own that a hold runs instead of showing the tooltip. Make it a
  shortcut to something the element's menu also offers, since the mouse and the keyboard have no hold.
* Interactions.Recognized - Reports what was asked for, how and how quickly, whichever input asked.
* Interactions.Options - The distances and times gestures are told apart by.

```xml
<UserControl xmlns:sx="http://sundew.dev/xaml" sx:Interactions.Mode="Unified">
```

### Interactions notes:
* The tooltip a hold shows is placed beside the finger rather than under it, stays for a moment after the finger
  lifts, and on an element that also has a context menu it adds a line saying that it can be swiped, so the slow
  gesture teaches the fast one.
* Text boxes keep their own touch behavior: a tap places the caret, a double tap selects a word, and the handles
  adjust the selection. Only the hold and the swipe change.
* On Windows, the mode turns off the platform's press and hold square for its window, and tells real mouse hover
  from the cursor Windows moves to where a finger was lifted, which would otherwise open a tooltip under it.
* The Avalonia tester's Interactions button opens a demo: a file list whose rows can be swiped and held, a toolbar
  whose buttons explain themselves, and a log of every request and the input it came from. The headless tests in
  `Sundew.Xaml.Avalonia.Development.Tests` drive it with simulated touch, pen, mouse and keyboard.
* Why: [Unifying interactions across form factors](https://blog.sundew.dev/blog/Unifying%20interactions%20across%20form%20factors/).

## Navigation (Avalonia, WinUI, Uno, WPF, MAUI and Blazor):
View model first navigation with routes, a back and a forward stack, results, dialogs and a history that is there
again after the app was closed or killed. `Sundew.Navigation` has no UI framework in it; it holds the navigators, the
session and a source generator. `Sundew.Xaml.Navigation.Avalonia` and `Sundew.Xaml.Navigation.Wpf` show the pages, on
the `http://sundew.dev/xaml` namespace, and `Sundew.Xaml.Navigation.WinUI` does so for WinUI 3 and Uno, in
`using:Sundew.Xaml.Navigation`. `Sundew.Xaml.Navigation.Maui` is for MAUI, on the `http://sundew.dev/xaml` namespace.
`Sundew.Navigation.Blazor` is for Blazor, in the browser, on a server and in hybrid apps.
* NavigationHost - Shows the page of a navigator with a transition, which plays in reverse when going back.
* NavigationHostPage - MAUI only: a `NavigationPage` whose stack follows the navigator, for the outermost navigator.
* WindowDialogPresenter - Shows dialogs in windows of their own, or in an overlay where there are none, as on Android
  and iOS and, since it has no modal windows, everywhere on Uno. Not on MAUI, which has no modal windows either.
* OverlayDialogPresenter - Shows dialogs in an overlay everywhere. In Blazor the overlay is a modal `dialog` element.
* BrowserHistory - Blazor only: keeps the address and the history of the browser in step with the navigators.
* NavigationView, BrowserNavigationStore - Blazor only: a base class for views, and a store in the storage of the browser.

```csharp
[RouteParameters]
public sealed partial record OrderParameters(int OrderId);

[Route("order")]
public sealed partial class OrderViewModel(OrderParameters parameters, INavigator navigator) : IRoutable<OrderParameters>
{
    [Persist] public string Note { get; set; } = string.Empty;

    public async Task ShowNextAsync()
        => await navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(parameters.OrderId + 1));
}

// Pairs OrderViewModel with OrderView; or name the view: [Route("order", View = typeof(OrderView))].
[assembly: ViewsByConvention]

var session = NavigationBuilder.Create(serviceProvider)
    .AddGeneratedRoutes()
    .AddGeneratedViews()
    .WithStore(new FileNavigationStore(path))
    .WithDialogPresenter(new WindowDialogPresenter())
    .Build();
await session.RestoreAsync<OrdersViewModel>(); // the start page if nothing was saved
```

```xml
<sx:NavigationHost xmlns:sx="http://sundew.dev/xaml" Navigator="{Binding Navigator}"/>
```

```csharp
// MAUI, where dialogs need the OverlayDialogPresenter:
protected override Window CreateWindow(IActivationState? activationState)
    => new(new NavigationHostPage { Navigator = session.Navigator });
```

```csharp
// Blazor. OrderView.razor starts with @inherits NavigationView<OrderViewModel>, and index.html links
// _content/Sundew.Navigation.Blazor/navigation.css.
builder.Services
    .AddScoped(services => NavigationBuilder.Create(services)
        .AddGeneratedRoutes()
        .AddGeneratedViews()
        .WithStore(new BrowserNavigationStore(services.GetRequiredService<IJSRuntime>()))
        .WithDialogPresenter(new OverlayDialogPresenter())
        .Build())
    .AddScoped<BrowserHistory>();
```

```razor
@* App.razor, in place of the Router *@
@inject BrowserHistory BrowserHistory
<NavigationHost Navigator="BrowserHistory.Session.Navigator" />
@code {
    protected override async Task OnInitializedAsync() => await BrowserHistory.RestoreAsync<OrdersViewModel>();
}
```

### Navigation notes:
* The outermost host in a window or on a screen carries out back requests: Android's back, the back button of a
  mouse and Alt+Left. The innermost navigator that can go back does so, a dialog with nothing to go back to closes, and
  a request nobody can use is left to the platform.
* The host of the outermost navigator saves the session when the app goes to the background and when the host goes off
  the screen, as it does when its window closes. That needs a store; an error while saving is logged.
* A page's state is captured whenever it is left, so `PageCache.Capacity` only decides how many pages are kept in
  memory: none on Android and iOS, 10 elsewhere, and it can change while the app runs.
* A view is a control, never a window, also when it is shown as a dialog. A dialog has a navigator of its own, so it
  can have several pages, and one that is open when the app closes is open again after the next start.
* Without a view of its own, a view model is shown with a data template, looked up from the host as usual. WinUI, Uno and
  MAUI have no such lookup, so there the host's `ViewTemplateSelector` chooses it.
* WinUI, Uno and WPF: `FadePageTransition` and `SlidePageTransition` come with the package, because the transitions of
  WinUI only work inside a `Frame`, and Uno and WPF have none. Another one is an `IPageTransition`.
* WPF: back requests are the command `NavigationCommands.BrowseBack`, so a button with that command goes back too, and
  is disabled when there is nothing to go back to. Its Backspace key is left out, since it would leave a page by accident.
* WPF: a dialog window only blocks the window it belongs to, and `DialogResult` cannot be set; a dialog is completed
  through its `INavigationScope`. Escape goes to the `IsCancel` button of the page, or closes the dialog if there is none.
* WPF: an overlay cannot cover what has a window handle of its own, such as a browser. Use `WindowDialogPresenter` there.
* WPF: the session is also saved when the user signs out or Windows shuts down.
* Uno with trimming or NativeAOT: an `x:Bind` with a mode also reads its path by reflection, and trimming removes the
  properties of a view model inside the one of the page. Keep them, with a `DynamicDependency` for instance, or the
  binding shows nothing. On WinUI, NativeAOT needs a class that implements `ICommand` to be `partial`.
* Uno in a browser: the session is saved when the tab is hidden, and files only last in the local folder of
  `ApplicationData`. They are stored a moment later, so a page that is reloaded right after a change can miss it.
* MAUI: every page of the outermost navigator is a page of MAUI, so transitions, the bar, the back button and the swipe
  back of iOS are the platform's. A view is a `ContentPage`, or any other view, which gets a page around it; set `Page.Title`
  or `NavigationPage.HasNavigationBar` and the like on that view. `Shell` has a navigation of its own and is not used.
* MAUI: a navigator inside a page, as in a tab, and a dialog are shown by a `NavigationHost`, whose views cannot be pages.
* MAUI on iOS: the swipe back goes back in the outermost navigator, also when one inside the page could. A page that refuses
  to be left goes and comes back, because iOS asks nobody. The bar's back button does the same if the view is a `ContentPage`.
* MAUI: pages that are not kept in the cache are empty on the stack, except the one below the current page, which one sees
  while swiping back. Two swipes in quick succession can show an empty page for a moment.
* Blazor: each page is an entry of the browser with its route as the address, such as `/order?OrderId=42` or
  `/workspace;order?OrderId=42` for a page inside a page. The buttons of the browser go back and forward in the navigators,
  and an address that is opened, pasted or clicked is navigated along. A dialog is an entry too, so back closes it, but it is
  not in the address. An address without a page raises `BrowserHistory.LinkFailed`; a link to one is left to the server.
* Blazor: a page that refuses to be left also keeps the browser where it is, but nothing keeps the user from closing the
  tab or going to another site.
* Blazor: `BrowserHistory` takes the place of the `Router`; do not use both. In a Blazor Web App, render the component with
  the host interactively from a page with `@page "/{*path:nonfile}"`. Prerendering shows the page of the address, and the
  saved session follows when the browser is connected.
* Blazor: the session is saved in the tab, or for all tabs with `BrowserStorage.Local`, after each navigation and when the
  tab is hidden or reloaded. On a server the last save can come too late, and what was typed since the last navigation is lost.
* Blazor: the cache keeps view models, and components are always created again. What should last belongs to the view model.
* Blazor: `Transition` is a CSS class for the page that comes, `sundew-fade`, `sundew-slide` or your own; the page also has
  `sundew-forward`, `sundew-back` or `sundew-replace`. The document scrolls to the top for a new page and back to where it
  was when going back; other elements that scroll do not.
* Blazor: `NavigationOptions` is also the name of a type of Blazor. In a component, say which with
  `@using NavigationOptions = Sundew.Navigation.NavigationOptions`.
* The Navigation button of the Avalonia, WinUI, Uno and WPF testers opens a demo with all of this and the history below it
  as text. The one of the MAUI tester takes the whole window, and closes from the menu of its bar.
  The one for Blazor is an app of its own, `Sundew.Navigation.Blazor.Development.Tester`.

## Theming (WPF):
* ThemeManager - A theme manager with support for themes, theme modes and automatic synchronization with system theme.
* ThemeResourceDictionary - A caching resource dictionary for managing themes.
* ThemeModeResourceDictionary - A caching resource dictionary for managing theme modes.

## Overlays:
The overlay windows live in the controls libraries themselves, in the `Sundew.Xaml.Controls.Overlays` namespace,
rather than in packages of their own.
* OverlayWindow - A click through overlay window, covering the work area of the monitor it is on. (WPF, Avalonia,
  WinUI)
* SubtitleOverlay - An overlay window for displaying subtitles. (WPF, Avalonia, WinUI)

### Overlay notes:
* WPF and Avalonia overlays are windows of the framework's, told not to take the mouse. WinUI cannot do that: a
  `Window` is given an opaque surface to be drawn onto when the window manager creates it and nothing said
  afterwards takes that away, so the WinUI overlay is a window created by `OverlayHostWindow`, with the styles a
  transparent overlay needs, drawn into as a XAML island.
* The window manager calls behind a click through overlay are the same whichever framework draws into the window,
  so `WindowsOverlayInterop` and `WindowsMouseHook` live in `Source/Shared/Overlays` and each platform library
  compiles its own copy, the way the XAML surface types are shared.
* Avalonia says the click through in three ways, because it is a window manager matter and not a framework one: an
  extended window style on Windows, `ignoresMouseEvents` on macOS, and an empty input shape on X11. A Wayland
  session proper has no way to say it from here, and there the overlay takes the mouse.
* The reveal effect, which punches a hole in the overlay around the cursor, is an opacity mask in WPF and Avalonia.
  WinUI has no such thing on an element, so `RevealMask` says it in composition instead: the element is captured
  onto a visual surface and drawn through a mask brush.

## Full windows:
* FullWindow - A window with no non client area, so that the caption, and the minimize, maximize and close
  buttons in it, are drawn as content like anything else. (WPF, Avalonia, WinUI, Uno)

### Full window notes:
* Each framework gives up its chrome in its own words. WPF sets `WindowStyle` to `None` and a `WindowChrome` with
  no caption buttons; Avalonia defaults `WindowDecorations` to `BorderOnly` with the client area extended over the
  decorations; WinUI tells the window's `OverlappedPresenter` to leave the title bar off. In all three the border
  is kept by default, so the window is still a window to the window manager: it resizes from its edges, snaps, and
  maximizes to the work area.
* The WinUI window is also the Uno one. The overlays beside it are WinUI 3 only, being drawn as a XAML island and
  placed with Win32, but a full window says everything it needs in `Microsoft.UI.Windowing` and
  `Microsoft.UI.Input`, which every Uno head has. Three things are not the same there: a backdrop needs the
  renderer chosen for it, as below; `MicaBackdrop.Kind` is not implemented in Uno, so Mica Alt asked for is Mica
  given and `ActualBackdrop` says `Mica`; and the heads with one surface and no second window to open, a phone, a
  tablet and the browser, have nothing for such a window to be.
* `ExtendsContentIntoTitleBar` is deliberately not what the WinUI window does. That one only draws the content up
  behind the title bar and leaves the system's caption buttons sitting on top of it, which is the opposite of
  letting the application make its own.
* `MinimizeCommand`, `MaximizeCommand`, `RestoreCommand`, `ToggleMaximizedCommand` and `CloseCommand` are what the
  buttons of a caption drawn as content bind to, and `IsMaximized` is what a button offering to maximize or restore
  reads to know which of the two it is showing. Each command knows when it cannot be used, so a button bound to one
  is disabled rather than doing nothing. They are a `WindowCommand`, shared as source from
  `Source/Shared/Windows`, because all three frameworks take an `ICommand` on a button.
* Moving the window by a caption of one's own is said differently in each. WPF hands a strip of the content back to
  the window manager with `CaptionHeight`; Avalonia answers the pointer press itself with `Window.BeginMoveDrag`;
  the WinUI window names the elements that are the caption, `FullWindow.SetCaption`, and their bounds are
  given to `InputNonClientPointerSource` as caption regions. Where the window manager is told, as in WPF and WinUI,
  double clicking the caption maximizes and restores and right clicking it opens the system menu, with nothing
  wired up for either.
* Telling the window manager about the press afterwards does not work in WinUI, which is why the caption is said as
  regions. `WM_NCLBUTTONDOWN` with `HTCAPTION` sent from a pointer handler leaves the window following the pointer
  with no button down, and it settles where the pointer is when the button comes up: the content of a WinUI window
  is drawn in an island of its own, which still holds the pointer when the move begins.
* In WPF, a button inside the strip that `CaptionHeight` hands back to the window manager has to say
  `WindowChrome.IsHitTestVisibleInChrome="True"`, or the caption takes the click before the button hears about it.
  `CaptionHeight` is zero by default, so there is no such strip until it is asked for.
* `Backdrop` asks the window manager to draw something of its own behind the content, `Mica`, `MicaAlt` or
  `Acrylic`, and `ActualBackdrop` says what came of the asking. A window with none of the system's chrome left over
  it is the very place for one. Only Windows 11 has any of them, so every other system the Avalonia window runs on
  answers `None` and the window is as opaque as any other. The value is a `WindowBackdrop`, shared as source from
  `Source/Shared/Windows` so that all three windows are asked the same way.
* Each framework is asked in its own words. WinUI is named a `SystemBackdrop` on the window and runs the controller
  behind it; Avalonia is asked for a `WindowTransparencyLevel` and reports the one it was given, Mica and Mica Alt
  both being Mica there; WPF has nothing of the sort, so `DWMWA_SYSTEMBACKDROP_TYPE` is said to the window manager
  directly.
* Asking for a backdrop hands the window's background over: it is made transparent while one is in effect and given
  back to the theme where none could be had. Without the second half, a system with no backdrop to give would show
  a black hole instead of an ordinary window.
* Uno draws a backdrop too, Mica and acrylic both, but only once the application has said which renderer its
  Windows head is to use. Left to choose, that head draws through OpenGL, and its OpenGL path never clears a
  surface that has been made see through, which is what a backdrop does to a window: everything ever drawn over
  the window stays on it. Open the backdrop picker in the tester, close it again, and the list it dropped is still
  painted over the content; the text grows heavier the longer it is drawn, being laid over itself frame after
  frame; and nothing covers it up, the tint slider at 1.00 included, nor does forcing the window to paint again
  with `InvalidateRect` or a resize. Saying
  `FeatureConfiguration.Rendering.UseVulkanOnWin32 = true` before the host is built settles it, with the drawing
  still on the graphics card; `UseOpenGLOnWin32 = false` settles it too and leaves the drawing to the processor.
  Both were measured with the picker opened and dismissed: clean content, crisp text, backdrop intact. Which
  renderer is running cannot be read back, so the window does not try to guess, and the desktop head of the Uno
  tester says the Vulkan line in its `Program.cs`.
* A backdrop on Uno costs something the renderer does not settle, and it is worth knowing before asking for one:
  that head draws no solid colour named as a `Background`. A `Border` or a panel given a `SolidColorBrush` to paint
  itself with is simply not drawn, whatever the colour, wherever it sits and whether or not it has a child; the
  child is drawn, and nothing behind it is covered. What is drawn is the same colour as a shape's `Fill`, and a
  `LinearGradientBrush` named as a `Background`, which says it is the solid background in particular and not
  backgrounds as such. Asking for a backdrop of `None` draws every one of them. The same window on WinUI draws
  them all with Mica in effect.
* That is what is behind the two things the tester shows. The tint over the backdrop is a shape rather than a
  border for this reason; as a border it moved its slider and its reading and changed nothing on screen, at 1.00
  as much as at 0.01. And the tint slider opens with no track behind its thumb and no fill in it, drawing in full
  the moment the pointer goes over it and staying right from then on, because the parts missing are the ones the
  theme paints with a solid background: the brush named before the first frame is dropped, while the one the theme
  sets again on being hovered is drawn. Setting the brush over again from code, once the window is up, draws it
  too. Neither renderer mends any of this, nor does turning the visual subtree skipping optimization off, nor
  keeping the title bar, nor resizing the window.
* None of it is this window's doing. A plain `Window` of that framework given a `MicaBackdrop`, with no full window
  anywhere in it, loses a plain `Border` laid over its content in the same way.
* WPF needs two further things that nothing says out loud. Its render target has to be cleared to transparent as
  well, through `HwndTarget.BackgroundColor`, or WPF paints the window's own colour over the backdrop; and the
  glass frame has to reach over the whole window, a `WindowChrome.GlassFrameThickness` of -1, because the backdrop
  is drawn into the frame the window manager keeps behind the window and a window with no frame has nowhere to put
  it. The asking also has to wait until the window is on screen, `Loaded` rather than `SourceInitialized`: before
  that the window manager turns it down.
* Nothing here says whether a backdrop is tinted light or dark. That follows the theme each framework reports to
  the window manager on its own.
* A backdrop the window manager draws is only drawn while the window is in the foreground. Measured on Windows 11
  with the window behind another, Mica goes from 238,244,249 to a flat 243,243,243 and acrylic likewise, in WPF and
  WinUI alike: both ask for a system backdrop, and that is what a system backdrop does. Avalonia does not change,
  what it draws there not being the window manager's backdrop at all.
* `IsBackdropAlwaysDrawn` on the WinUI window says to go on drawing it anyway. The backdrop is then not named on
  the window but run by a controller of the window's own, a `MicaController` or a `DesktopAcrylicController` given
  a `SystemBackdropConfiguration` whose `IsInputActive` is true whatever the window is doing. It is the same
  backdrop, and measured behind another window it does not change: Mica stays at 238,244,249 and acrylic at
  252,249,252, where without it they go flat. The light and dark of it is still followed, that being the window's
  to say and not the window manager's.
* There is no such option on the WPF window, and the reason is worth writing down. The only way to keep a system
  backdrop drawn is to run that controller, which wants a composition target a WinUI 3 window has and a WPF window
  does not. The older way, an undocumented accent policy asking for blur behind the window, no longer draws
  anything on Windows 11: tried on build 26300 with both `ACCENT_ENABLE_ACRYLICBLURBEHIND` and
  `ACCENT_ENABLE_BLURBEHIND`, and with two different tints, it reports success and leaves the window a flat
  colour, so it is not shipped. Uno has the controller types and none of what they do, so the option is not there
  either and a full window keeps the backdrop the framework hands out.
* MAUI has no full window. Its `Window` is not a window of the platform's but a page host, and what chrome
  there is belongs to the native window underneath it, which MAUI exposes nothing to say this to.

## Visibility:
* `Appearance.Visibility` - An attached property saying how an element is to be seen, adding to the three states a
  framework's own visibility has a fourth, `Invisible`, for an element that draws nothing and is still there in full.
  (WPF, Avalonia, WinUI, Uno, MAUI)
* `StringNotNullOrEmptyToVisibilityConverter` - A converter giving `Visible` for a string with something in it and
  `NotVisibleVisibility` for one without, to the `Visibility` of this library rather than the framework's, so it is
  bound to `Appearance.Visibility`. `NotVisibleVisibility` is `Collapsed` unless it is said otherwise.
  (WPF, Avalonia, WinUI, Uno, MAUI)

```xaml
<Button sx:Appearance.Visibility="Invisible" Content="Still read out, never seen"/>
```

It is an ordinary attached property, so it is said in a style or a trigger as readily as on the element:

```xaml
<Style TargetType="Button">
  <Setter Property="sx:Appearance.Visibility" Value="Collapsed"/>
</Style>
```

What `Invisible` is for is the affordance that is only shown once it is reached for, and the trigger wants
`IsKeyboardFocused` beside `IsMouseOver` rather than `IsMouseOver` alone. A command nobody can see is one nobody
can tab to either unless focusing it shows it, and the pairing costs one more trigger:

```xaml
<Style TargetType="Button">
  <Setter Property="sx:Appearance.Visibility" Value="Invisible"/>
  <Style.Triggers>
    <Trigger Property="IsMouseOver" Value="True">
      <Setter Property="sx:Appearance.Visibility" Value="Visible"/>
    </Trigger>
    <Trigger Property="IsKeyboardFocused" Value="True">
      <Setter Property="sx:Appearance.Visibility" Value="Visible"/>
    </Trigger>
  </Style.Triggers>
</Style>
```

A binding says the same four states through the converter, and which of them an empty string comes to is the
converter's own `NotVisibleVisibility`:

```xaml
<sx:StringNotNullOrEmptyToVisibilityConverter x:Key="SubtitleVisibility" NotVisibleVisibility="Invisible"/>
...
<TextBlock Text="{Binding Subtitle}"
           sx:Appearance.Visibility="{Binding Subtitle, Converter={StaticResource SubtitleVisibility}}"/>
```

Left unsaid it is `Collapsed`, which is what such a converter is usually taken to mean. Saying `Invisible` is what
keeps the element's place in the layout and its place in the automation tree while the string is empty, so nothing
below it moves as the text comes and goes and a test can still find it by name. `Hidden` keeps the place and gives
up the rest.

### Visibility notes:
* `Visible`, `Hidden` and `Collapsed` are the framework's own visibility and nothing more, so an element asked for
  one of those behaves exactly as it would had its own property been set. `Invisible` is the one that is added: the
  element is laid out where it was, takes the mouse, is focusable and is found by UI automation, and nothing of it
  is seen. Being found is what tells it apart from `Hidden`, which is not drawn either but is out of reach. The
  name says only the half of it that is obvious: an invisible element is as live as a visible one, and a pointer
  that lands on it still lands on it.
* The value is one `Visibility` on every platform, and each framework is told it in whichever of its own terms
  comes closest. Where a framework has no word for a state, it is said the way it would otherwise be written by
  hand rather than left out, so the same XAML reads the same everywhere.
* `Sundew.Xaml.Controls.Visibility` deliberately carries the same name as the framework's own, and the cost of that
  is worth stating. Inside this library it hides `System.Windows.Visibility` and `Microsoft.UI.Xaml.Visibility`
  outright, because C# looks in enclosing namespaces before using directives, so every place here that means the
  framework's one says so in full. In code of your own the two namespaces together give `CS0104` on a bare
  `Visibility`, which is a compiler error rather than a silent swap, and a `using Visibility = ...` alias settles
  it. The name is kept because the property is `Visibility`, the four states read as visibility, and the alternative
  was a second name for one idea.
* An invisible element is still focusable, and that is on purpose, but it has one edge worth knowing. WPF draws
  `FocusVisualStyle` into the adorner layer, which is not the element's own visual and so is not under its opacity
  mask: an invisible element that takes keyboard focus draws its dotted focus rectangle around nothing at all, seen
  on screen with the rest of the button not there. Reading it as a bug in the mask is the wrong way round. It is the
  framework saying that something reachable is being kept unseen, which is exactly what asking for `Invisible`
  without a focus trigger does, and the fix is the trigger above rather than taking focus away. Taking it away
  instead would leave the command reachable by UI automation and by the mouse and by nothing else, which is a worse
  place to be than a stray rectangle.
* WPF and Avalonia have the thing `Invisible` is said with. An opacity mask is applied after an element has drawn
  itself and is no part of hit testing or of automation, so a mask with no alpha in it is exactly this state:
  `UIElement.OpacityMask` in WPF and `Visual.OpacityMask` in Avalonia.
* How far apart `Invisible` and `Hidden` are under automation is worth stating plainly, because on WPF it is
  further than it sounds. Driven with FlaUI against a window of buttons, an invisible button comes back from
  `FindFirstDescendant` by automation id with `IsOffscreen` false, its real bounding rectangle, `IsKeyboardFocusable`
  true and a clickable point, and it can be clicked by `Invoke`, by `Click(moveMouse: false)` and by
  `Click(moveMouse: true)` alike, including a button with no reveal trigger at all that is never drawn at any
  point. A hidden one and a collapsed one are not returned by that search at all. They are not merely marked as
  off screen, they are not there to be found, so a test or a screen reader cannot reach them by name.
* Neither WinUI nor Uno has an opacity mask on an element, which is the same gap `Overlays.RevealMask` fills with
  composition. A mask that is empty needs none of that, so it is said with `Opacity` instead, which comes to the
  same picture and costs nothing. Opacity is no part of hit testing and no part of what the automation tree holds,
  so the element is still there in full.
* MAUI has no opacity mask either, and opacity is the wrong thing to reach for in its place: a view at no opacity is
  taken off the Apple platforms' accessibility tree and out of their hit testing altogether, which is the one thing
  this state is for. `Clip` is the thing that does hold. It is a mask the platform applies to what the view drew, by
  a layer mask on the Apple platforms, a clip path on Android and a composition clip on Windows, none of which the
  platform asks about when it hit tests or when it walks its accessibility tree, so clipped to nothing the element
  is still laid out, still touchable and still read out.
* Avalonia and MAUI say visibility with one `IsVisible` rather than with three states, and a view that is not
  visible is not laid out either, which is `Collapsed`. There is nothing for `Hidden` to be on either of them, nor
  on WinUI and Uno, whose visibility has the two states and no more, so there it is the element left visible, and so
  still laid out, drawn through the empty mask or at no opacity and taken out of input. One thing does not follow:
  WPF puts a hidden element out of UI automation's reach entirely, and these leave it reachable and merely say it
  is off screen, which is why `Invisible` is the state to ask for when being found matters and `Hidden` the one to
  ask for when only the layout does.
* The converter is the same type on every platform and is what the subtitle overlay's own template now uses: it
  binds `sx:Appearance.Visibility` rather than the framework's visibility, which is what lets one converter serve
  WPF, Avalonia, WinUI, Uno and MAUI alike and gives such a binding the fourth state for free. It moved out of
  `Sundew.Xaml.Controls.Overlays` into `Sundew.Xaml.Controls` with that change, being no longer about overlays.
  XAML written against the `sx` prefix does not notice, both namespaces being mapped to the one XML namespace, but
  a direct `using:Sundew.Xaml.Controls.Overlays` reference to it does.
* Only the empty half of the converter is open to being said. A string with something in it is `Visible` and there
  is no property to say otherwise, because the converter would then no longer be a converter from a string to a
  visibility but a pair of arbitrary states, which a binding to `Appearance.Visibility` can already say for itself.
  What an empty string comes to is the half that genuinely differs between one use and the next, which is why
  `NotVisibleVisibility` is the one of the two that is a property. A value that is not a string at all is not a
  string that is there, and is converted the way an empty one is rather than being treated as an error.
* `NotVisibleVisibility` is a plain property and not an attached or dependency one, so it is said on the converter
  where the converter is declared and is not itself bindable. A converter instance carries that one answer for
  every binding that uses it, so two different answers want two instances under two keys rather than one shared.
* The property takes over the ones it says itself with. While an element is invisible or hidden, the mask, the
  opacity, the clip and the hit testing flag are local values of this property's, and leaving that state clears them
  rather than putting back values of the element's own, so an element that is already masked or clipped is not one
  to make invisible this way. The framework's own visibility is likewise set directly, which overrides a style or a binding on it: an
  element is told how to be seen in one of the two ways, not both.

### The four states on Avalonia:
Worth showing on its own, because Avalonia has the one `IsVisible` to say all of them with and it is the platform
where it is least obvious that there is room for four. Measured on a 20 by 20 black border in a white window,
rendered by Skia into a headless top level, with the space taken from the same border as the first of two children
of a stack panel:

| | centre pixel | space kept | hit tested | read as on screen |
| --- | --- | --- | --- | --- |
| `Visible` | black | 50x20 | yes | yes |
| `Hidden` | white | 50x20 | **no** | yes |
| `Collapsed` | white | **given up** | — | **no** |
| `Invisible` | white | 50x20 | yes | yes |

`Collapsed` is `IsVisible` false and nothing else: the panel asks 30 high with the border visible and 10 with it
collapsed, which is the state Avalonia's one property already is. `Hidden` and `Invisible` both keep the space and
draw nothing, and the hit testing is what tells them apart. The last column is `AutomationPeer.IsOffscreen`, and it
is the one place Avalonia does not follow WPF: a hidden element is read as on screen here and is not there.
