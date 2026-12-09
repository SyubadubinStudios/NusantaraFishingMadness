using Avalonia;
using NusantaraFishing.Client;
using ReactiveUI.Avalonia;

namespace NusantaraFishing.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppHost.Arguments = args;
        StartupDiagnostics.Start(args.Contains("--startup-profile"));
        AppBuilder.Configure<App>().UsePlatformDetect().UseReactiveUI(_ => { }).LogToTrace()
            .StartWithClassicDesktopLifetime(args);
    }
}
