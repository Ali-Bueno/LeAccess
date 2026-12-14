using System;
using System.IO;
using LeAccess.Accessibility.Audio;

namespace LeAccess.Accessibility.Exploration;

// The turn countdown's own output and its three bundled one-shots (turn-far, turn-near, turn-here), centred. Not the
// beacon's output or volume: the countdown stays audible with the beacon's Volume at 0.
/// <remarks>See reference/route-trace.md.</remarks>
internal static class TurnCountdownAudio
{
    private static readonly string[] Resources = { "turn-far", "turn-near", "turn-here" };
    private static readonly Lazy<float[]>[] Clips = { Load(0), Load(1), Load(2) };
    private const double RetrySeconds = 5;
    private static readonly string[] LoadFailures = new string[3];
    private static readonly CountdownBeeps Beeps = new(line => Plugin.Log.LogInfo(line));
    private static RadarAudioOutput _output;
    private static float _gain;
    private static double _nextRetry;
    private static string _lastFailure;

    /// <summary>The sound as centred stereo at the given gain (volume percent as a factor); empty when it did not load.</summary>
    internal static float[] Build(int sound, float gain)
    {
        float[] clip = sound >= 0 && sound < Clips.Length ? Clips[sound].Value : Array.Empty<float>();
        var samples = new float[clip.Length * 2];
        for (int frame = 0; frame < clip.Length; frame++)
        {
            float value = Math.Clamp(clip[frame] * gain, -1f, 1f);
            samples[frame * 2] = samples[frame * 2 + 1] = value;
        }
        return samples;
    }

    /// <summary>
    /// Queues a due beep; where describes it for the log. True the first time this session a beep cannot play because
    /// its sound failed to load: the caller says so once.
    /// </summary>
    internal static bool Queue(int sound, int volume, string where)
    {
        bool loaded = sound >= 0 && sound < Clips.Length && Clips[sound].Value.Length > 0;
        string failure = sound >= 0 && sound < LoadFailures.Length ? LoadFailures[sound] : "no such sound";
        bool unavailable = Beeps.Queue(sound, where, loaded, failure, volume);
        if (Beeps.Pending >= 0) _gain = volume / 100f;
        return unavailable;
    }

    // Every frame: plays the waiting beep when the output is free; a newer beep replaces one still waiting.
    internal static void Play(double now, int bufferMilliseconds)
    {
        if (Beeps.Pending < 0) return;
        if (!EnsureOutput(now, bufferMilliseconds) || _output.IsPlaying) return;
        _output.Play(Build(Beeps.Take(), _gain));
    }

    internal static void Silence()
    {
        Beeps.Drop("silenced");
        _output?.Silence();
    }

    internal static void Cleanup()
    {
        Silence();
        Beeps.Reset();
        _output?.Dispose();
        _output = null;
        _nextRetry = 0;
        _lastFailure = null;
    }

    private static bool EnsureOutput(double now, int bufferMilliseconds)
    {
        if (_output?.IsRunning == true) return true;
        if (now < _nextRetry) return false;
        _nextRetry = now + RetrySeconds;
        try
        {
            if (_output == null)
            {
                _output = new RadarAudioOutput("Turn countdown", bufferMilliseconds);
                return true;
            }
            bool recovered = _output.TryRecover(out string status);
            if (status != null && status != _lastFailure)
            {
                if (recovered) Plugin.Log.LogInfo(status);
                else Plugin.Log.LogWarning(status);
            }
            _lastFailure = recovered ? null : status;
            return recovered;
        }
        catch (Exception ex)
        {
            if (_lastFailure != ex.Message) Plugin.Log.LogWarning($"Turn countdown audio initialization failed: {ex.Message}");
            _lastFailure = ex.Message;
            return false;
        }
    }

    private static Lazy<float[]> Load(int sound) => new(() =>
    {
        string name = Resources[sound];
        try
        {
            using Stream stream = typeof(TurnCountdownAudio).Assembly.GetManifestResourceStream($"LeAccess.Sounds.{name}.wav");
            return PcmWaveReader.ReadMono48(stream);
        }
        catch (Exception ex)
        {
            LoadFailures[sound] = $"{name}:{ex.GetType().Name}";
            Plugin.Log.LogWarning($"Turn countdown sound unavailable: {name}: {ex.Message}");
            return Array.Empty<float>();
        }
    });
}
