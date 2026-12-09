namespace NusantaraFishing.Client;

/// <summary>
/// A platform PCM stream (interleaved stereo float) that the game's mixer feeds each frame.
/// Used where ThreeNet cannot open the audio device itself, such as Android.
/// </summary>
public interface IAudioOutput : IDisposable
{
    int SampleRate { get; }

    /// <summary>Frames written but not yet played.</summary>
    int QueuedFrames { get; }

    void Write(ReadOnlySpan<float> stereo);
    void Pause();
    void Resume();
}
