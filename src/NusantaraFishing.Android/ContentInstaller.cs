using Android.Content;
using Android.Content.Res;

namespace NusantaraFishing.Android;

/// <summary>
/// The 3D core loads models, textures and audio by file path, so the APK's <c>content/</c> assets are
/// copied once per app version into private storage as <c>&lt;root&gt;/assets/...</c>.
/// </summary>
internal static class ContentInstaller
{
    private const string Source = "content";

    public static string Root(Context context) => Path.Combine(context.FilesDir!.AbsolutePath, "content");

    private static string Stamp(Context context)
    {
        var info = context.PackageManager!.GetPackageInfo(context.PackageName!, 0)!;
        return $"{info.LongVersionCode}-{info.LastUpdateTime}";
    }

    private static string StampPath(Context context) => Path.Combine(Root(context), ".installed");

    public static bool IsCurrent(Context context) =>
        File.Exists(StampPath(context)) && File.ReadAllText(StampPath(context)) == Stamp(context);

    public static Task InstallAsync(Context context, IProgress<double> progress) => Task.Run(() =>
    {
        var assets = context.Assets!;
        var root = Root(context);
        var staging = root + ".staging";
        if (Directory.Exists(staging)) Directory.Delete(staging, true);
        var files = new List<string>();
        Collect(assets, Source, files);
        if (files.Count < 2) throw new IOException("Game content is missing from the package.");
        var buffer = new byte[1 << 20];
        for (var i = 0; i < files.Count; i++)
        {
            var target = Path.Combine(staging, "assets", files[i][(Source.Length + 1)..]);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using (var input = assets.Open(files[i], Access.Streaming))
            using (var output = File.Create(target))
            {
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0) output.Write(buffer, 0, read);
            }
            progress.Report((i + 1) / (double)files.Count);
        }
        File.WriteAllText(Path.Combine(staging, ".installed"), Stamp(context));
        // Swap only after a complete copy, so an interrupted first launch retries cleanly.
        if (Directory.Exists(root)) Directory.Delete(root, true);
        Directory.Move(staging, root);
    });

    private static void Collect(AssetManager assets, string path, List<string> files)
    {
        var children = assets.List(path) ?? [];
        if (children.Length == 0) { files.Add(path); return; }
        foreach (var child in children) Collect(assets, path + "/" + child, files);
    }
}
