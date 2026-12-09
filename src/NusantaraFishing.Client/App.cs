using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Platform;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace NusantaraFishing.Client;

/// <summary>Shared Avalonia application: a window on desktop, a single full-screen view on Android.</summary>
public sealed class App : Application
{
    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
            // Android: the activity asks for its view (again after a recreation), so one host is kept.
            activity.MainViewFactory = () => mobileHost ??= CreateMobileHost();
        else if (ApplicationLifetime is ISingleViewApplicationLifetime single)
            single.MainView = CreateMobileHost();
        base.OnFrameworkInitializationCompleted();
    }

    private ContentControl? mobileHost;

    // The game view and the first-run preparing view swap inside one stable host control.
    private ContentControl CreateMobileHost()
    {
        var host = new ContentControl();
        host.Content = AppHost.PrepareContent is null ? CreateMobileView() : new PreparingView(host, CreateMobileView);
        return host;
    }

    private GameView CreateMobileView()
    {
        var view = new GameView();
        // Android may kill a backgrounded app without notice, so progress is saved on every pause.
        if (TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime lifetime)
        {
            lifetime.Deactivated += (_, e) => { if (e.Kind == ActivationKind.Background) view.Suspend(); };
            lifetime.Activated += (_, e) => { if (e.Kind == ActivationKind.Background) view.Resume(); };
        }
        return view;
    }
}

/// <summary>First-launch screen shown while the host unpacks the game content.</summary>
internal sealed class PreparingView : UserControl
{
    public PreparingView(ContentControl host, Func<Control> next)
    {
        Background = Brush.Parse("#102E3B");
        var bar = new ProgressBar { Minimum = 0, Maximum = 1, Height = 6, Width = 320, Foreground = Brush.Parse("#F1BB70") };
        var caption = new TextBlock { Text = Localization.T("Menyiapkan data permainan…"), Foreground = Brushes.White, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center };
        var panel = new StackPanel { Spacing = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(new TextBlock { Text = "NUSANTARA FISHING MADNESS", Foreground = Brushes.White, FontSize = 26, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
        panel.Children.Add(caption);
        panel.Children.Add(bar);
        panel.Children.Add(new TextBlock { Text = "Ariana Mischa Fadhila · Syubadubin Studios", Foreground = Brush.Parse("#9EB8BE"), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center });
        Content = panel;
        AttachedToVisualTree += async (_, _) =>
        {
            try
            {
                AppHost.Log("content install start");
                await AppHost.PrepareContent!(new Progress<double>(value => bar.Value = value));
                AppHost.Log("content install done");
                host.Content = next();
                AppHost.Log("game view shown");
            }
            catch (Exception ex)
            {
                AppHost.Log("content install failed: " + ex);
                bar.IsVisible = false;
                caption.Text = Localization.T("Data permainan gagal disiapkan: ") + ex.Message;
            }
        };
    }
}

/// <summary>Desktop window hosting the shared <see cref="GameView"/>.</summary>
public sealed class MainWindow : Window
{
    public MainWindow()
    {
        StartupDiagnostics.Mark("window-constructor");
        Title = "Nusantara Fishing Madness 3D • Syubadubin Studios";
        Width = 1440; Height = 900; MinWidth = 1080; MinHeight = 720;
        Background = Brush.Parse("#102E3B");
        var view = new GameView();
        Content = view;
        view.CloseRequested += Close;
        Opened += (_, _) => view.Start();
        Deactivated += (_, _) => view.ReleaseInput();
        Closed += (_, _) => view.Shutdown();
    }
}
