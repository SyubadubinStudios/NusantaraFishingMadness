using Android.Media;
using NusantaraFishing.Client;

namespace NusantaraFishing.Android;

/// <summary>
/// Streams the game's offline ThreeNet mix through an <see cref="AudioTrack"/>. ThreeNet's own device
/// output aborts on Android because its native audio backend has no Android context.
/// </summary>
internal sealed class AndroidAudioOutput : IAudioOutput
{
    private readonly AudioTrack track;
    private long framesWritten;
    private float[] scratch = [];

    public AndroidAudioOutput()
    {
        SampleRate = 44100;
        var format = new AudioFormat.Builder()
            .SetEncoding(Encoding.PcmFloat)!
            .SetSampleRate(SampleRate)!
            .SetChannelMask(ChannelOut.Stereo)!
            .Build()!;
        var attributes = new AudioAttributes.Builder()
            .SetUsage(AudioUsageKind.Game)!
            .SetContentType(AudioContentType.Music)!
            .Build()!;
        var minimum = AudioTrack.GetMinBufferSize(SampleRate, ChannelOut.Stereo, Encoding.PcmFloat);
        if (minimum <= 0) throw new InvalidOperationException("Android audio output is unavailable.");
        // Room for the mixer's ~120 ms target plus scheduling jitter.
        var bytes = Math.Max(minimum, SampleRate * 2 * sizeof(float) / 4);
        try
        {
            track = new AudioTrack.Builder()
                .SetAudioAttributes(attributes)!
                .SetAudioFormat(format)!
                .SetBufferSizeInBytes(bytes)!
                .SetTransferMode(AudioTrackMode.Stream)!
                .Build()!;
            track.Play();
        }
        catch (Java.Lang.Exception ex) { throw new InvalidOperationException(ex.Message, ex); }
    }

    public int SampleRate { get; }

    public int QueuedFrames
    {
        get
        {
            // The playback head is a wrapping 32-bit frame counter.
            var played = track.PlaybackHeadPosition & 0xFFFFFFFFL;
            var queued = (framesWritten & 0xFFFFFFFFL) - played;
            if (queued < 0) queued += 1L << 32;
            return (int)Math.Min(queued, int.MaxValue);
        }
    }

    public void Write(ReadOnlySpan<float> stereo)
    {
        if (scratch.Length < stereo.Length) scratch = new float[stereo.Length];
        stereo.CopyTo(scratch);
        var written = track.Write(scratch, 0, stereo.Length, WriteMode.NonBlocking);
        if (written > 0) framesWritten += written / 2;
    }

    public void Pause() { track.Pause(); track.Flush(); framesWritten = track.PlaybackHeadPosition & 0xFFFFFFFFL; }

    public void Resume() => track.Play();

    public void Dispose() { track.Stop(); track.Release(); track.Dispose(); }
}
