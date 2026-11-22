namespace Sundew.Xaml.Uno.Development.Tester.Droid;

using System;
using Android.Runtime;
using global::Uno.UI.Hosting;

[global::Android.App.ApplicationAttribute(
    Label = "@string/ApplicationName",
    Icon = "@mipmap/icon",
    LargeHeap = true,
    HardwareAccelerated = true,
    Theme = "@style/Theme.App.Starting"
)]
public class Application : global::Uno.UI.Runtime.Android.NativeApplication
{
    public Application(IntPtr javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    // Uno 7 asks the native application for the host rather than being handed the app to make one from, so this
    // head says here what the desktop, iOS and WebAssembly heads say in their own entry points.
    protected override UnoPlatformHost CreateHost()
    {
        return UnoPlatformHostBuilder.Create()
            .App(() => new App())
            .UseAndroid()
            .Build();
    }
}

