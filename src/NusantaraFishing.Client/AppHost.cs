namespace NusantaraFishing.Client;

/// <summary>
/// Platform facts the shared game UI needs from its host. The desktop host reads assets beside the
/// executable; the Android host extracts them from the APK into private storage first.
/// </summary>
public static class AppHost
{
    /// <summary>Command-line switches (review and diagnostic modes). Empty on mobile.</summary>
    public static string[] Arguments { get; set; } = [];

    /// <summary>Folder that contains the <c>assets/</c> tree (models, textures, audio, art).</summary>
    public static string AssetRoot { get; set; } = AppContext.BaseDirectory;

    /// <summary>Folder for the save, settings, crash reports and local server data.</summary>
    public static string DataRoot { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SyubadubinStudios", "NusantaraFishingMadness");

    /// <summary>True on touch-first hosts: compact layout, on-screen controls, no bundled local server.</summary>
    public static bool IsMobile { get; set; }

    /// <summary>
    /// Optional first-run step (for example unpacking assets from an APK). The UI shows progress
    /// from 0 to 1 and creates the game view once the task completes.
    /// </summary>
    public static Func<IProgress<double>, Task>? PrepareContent { get; set; }

    /// <summary>Creates the audio stream on hosts where ThreeNet cannot open the device (null: native device).</summary>
    public static Func<IAudioOutput>? CreateAudioOutput { get; set; }

    /// <summary>Diagnostic sink for platform logs (Android logcat). Desktop writes nothing by default.</summary>
    public static Action<string> Log { get; set; } = _ => { };

    /// <summary>Starts the bundled co-op server process. False where child processes are not allowed.</summary>
    public static bool CanHostLocalServer => !IsMobile;
}
