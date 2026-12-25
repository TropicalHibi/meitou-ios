namespace Meitou.Game.Audio;

/// <summary>
/// An open sound output that pulls blocks from the mixer until it is disposed.
/// </summary>
internal interface IAudioOutput : IDisposable
{
    /// <summary>
    /// The output's name.
    /// </summary>
    string DeviceName { get; }

    /// <summary>
    /// The outputs <see cref="UseDevice"/> takes; empty where the system chooses.
    /// </summary>
    IReadOnlyList<string> Devices { get; }

    /// <summary>
    /// The microphones; empty where there are none to choose.
    /// </summary>
    IReadOnlyList<string> InputDevices { get; }

    /// <summary>
    /// Plays on a named output; null: the system default.
    /// </summary>
    void UseDevice(string? deviceName);
}

/// <summary>
/// Opens the output: <paramref name="fill"/> gets an array of interleaved stereo samples and its frame count, on the output's own thread.
/// Null, with the reason, when there is no sound.
/// </summary>
internal delegate IAudioOutput? OpenAudioOutput(int sampleRate, Action<float[], int> fill, string? deviceName, out string? error);
