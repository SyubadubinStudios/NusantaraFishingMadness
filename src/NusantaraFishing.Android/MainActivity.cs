using Android.Views;
using Android.App;
using Android.Content.PM;
using System.Runtime.CompilerServices;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using NusantaraFishing.Client;
using ReactiveUI.Avalonia;

namespace NusantaraFishing.Android;

[Application(Label = "Nusantara Fishing", Icon = "@mipmap/ic_launcher", RoundIcon = "@mipmap/ic_launcher_round", AllowBackup = true)]
public sealed class GameApplication : AvaloniaAndroidApplication<App>
{
    public GameApplication(IntPtr handle, JniHandleOwnership ownership) : base(handle, ownership)
    {
#if DEBUG
        // Startup failures inside type initializers can abort before managed logging is ready.
        AppDomain.CurrentDomain.FirstChanceException += (_, e) =>
        {
            var x = e.Exception;
            var text = "";
            for (var i = 0; x is not null && i < 6; i++, x = x.InnerException)
                text += x.GetType().FullName + " | " + (x as TypeInitializationException)?.TypeName + "\n" + x.StackTrace + "\n";
            global::Android.Util.Log.Warn("NFM", text);
        };
#endif
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        // SkiaSharp's SKObject static constructor creates SKColorSpace objects, which register their
        // handles under the same lock. When the first Skia object is created elsewhere, mono runs that
        // constructor while the lock is held and aborts with LockRecursionException. Run it up front.
        RuntimeHelpers.RunClassConstructor(typeof(SkiaSharp.SKObject).TypeHandle);
        AppHost.IsMobile = true;
        AppHost.CreateAudioOutput = () => new AndroidAudioOutput();
        AppHost.Log = message => global::Android.Util.Log.Info("NFM", message);
        AppHost.DataRoot = Path.Combine(FilesDir!.AbsolutePath, "save");
        AppHost.AssetRoot = ContentInstaller.Root(this);
        AppHost.PrepareContent = ContentInstaller.IsCurrent(this) ? null : progress => ContentInstaller.InstallAsync(this, progress);
        return base.CustomizeAppBuilder(builder).UseReactiveUI(_ => { });
    }
}

[Activity(Name = "com.syubadubin.nusantarafishing.MainActivity", Label = "Nusantara Fishing", Theme = "@style/NusantaraTheme", MainLauncher = true, Exported = true,
    ScreenOrientation = ScreenOrientation.SensorLandscape, ResizeableActivity = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.Density)]
public sealed class MainActivity : AvaloniaMainActivity
{
    // Avalonia turns only finger contacts into touch events. Injected input (adb, some accessibility and
    // remote-control tools) reports an unknown tool type, which Avalonia would drop, so it is relabelled.
    public override bool DispatchTouchEvent(MotionEvent? e)
    {
        if (e is null || !HasUnknownTool(e)) return base.DispatchTouchEvent(e);
        using var finger = AsFinger(e);
        return base.DispatchTouchEvent(finger);
    }

    private static bool HasUnknownTool(MotionEvent e)
    {
        for (var i = 0; i < e.PointerCount; i++)
            if (e.GetToolType(i) == MotionEventToolType.Unknown) return true;
        return false;
    }

    private static MotionEvent AsFinger(MotionEvent e)
    {
        var count = e.PointerCount;
        var properties = new MotionEvent.PointerProperties[count];
        var coords = new MotionEvent.PointerCoords[count];
        for (var i = 0; i < count; i++)
        {
            properties[i] = new MotionEvent.PointerProperties();
            e.GetPointerProperties(i, properties[i]);
            if (properties[i].ToolType == MotionEventToolType.Unknown) properties[i].ToolType = MotionEventToolType.Finger;
            coords[i] = new MotionEvent.PointerCoords();
            e.GetPointerCoords(i, coords[i]);
        }
        return MotionEvent.Obtain(e.DownTime, e.EventTime, e.Action, count, properties, coords, e.MetaState,
            e.ButtonState, e.XPrecision, e.YPrecision, e.DeviceId, e.EdgeFlags, e.Source, e.Flags)!;
    }
}

