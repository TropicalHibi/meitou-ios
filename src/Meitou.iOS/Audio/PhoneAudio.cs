using System.Runtime.InteropServices;
using AudioToolbox;
using AVFoundation;
using Meitou.Game.Audio;

namespace Meitou.Ios.Audio;

/// <summary>
/// The phone's sound, through one of Apple's audio queues: it asks <see cref="MixBlocks"/> for the next block whenever it has played one. The ring
/// switch mutes it, and it stops for a call, for another app's sound and while the app is away. iOS chooses the speaker or the headphones.
/// </summary>
internal sealed unsafe class PhoneAudio : IAudioOutput
{
    /// <summary>
    /// The blocks waiting in the queue, about 90 ms of sound, as on the desktop.
    /// </summary>
    private const int Buffers = 4;

    /// <summary>
    /// Bytes per frame: two samples.
    /// </summary>
    private const int FrameBytes = 2 * sizeof(float);

    /// <summary>
    /// Guards the queue: the notifications come on the main thread, the game opens and closes the sound on its own.
    /// </summary>
    private readonly object _lock = new();

    /// <summary>
    /// The sample rate in Hz.
    /// </summary>
    private readonly int _sampleRate;

    /// <summary>
    /// The mixer's finished blocks.
    /// </summary>
    private readonly MixBlocks _blocks;

    /// <summary>
    /// The block being handed to the queue.
    /// </summary>
    private readonly float[] _mix = new float[AudioOutput.BlockFrames * 2];

    /// <summary>
    /// The notifications listened to.
    /// </summary>
    private readonly NSObject[] _observers;

    /// <summary>
    /// The audio queue; null once closed, or when iOS gave no new one after its audio restarted.
    /// </summary>
    private OutputAudioQueue? _queue;

    /// <summary>
    /// The queue was started and not paused since.
    /// </summary>
    private bool _playing;

    /// <summary>
    /// The app is in the background, where nothing may start the sound again.
    /// </summary>
    private bool _away;

    /// <summary>
    /// Opens a queue, starts it and listens for interruptions.
    /// </summary>
    private PhoneAudio(int sampleRate, Action<float[], int> fill)
    {
        _sampleRate = sampleRate;
        _blocks = new MixBlocks(sampleRate, fill);
        _queue = OpenQueue();

        // Before the start, so that no interruption is missed.
        _observers =
        [
            AVAudioSession.Notifications.ObserveDidBecomeInactive((_, _) => Pause("interrupted")),
            AVAudioSession.Notifications.ObserveResumptionRecommendation((_, told) => FollowRecommendation(told.Notification)),
            AVAudioSession.Notifications.ObserveMediaServicesWereReset((_, _) => Reopen()),
            UIApplication.Notifications.ObserveDidEnterBackground((_, _) => Leave()),
            UIApplication.Notifications.ObserveDidBecomeActive((_, _) => Return()),
        ];

        Resume();
    }

    /// <summary>
    /// The kind of speaker or headphones iOS plays on now. Not its name: the log has this line, players attach the log to public reports, and headphones
    /// are often named after their owner.
    /// </summary>
    public string DeviceName => string.Join(", ", AVAudioSession.SharedInstance().CurrentRoute.Outputs.Select(output => output.PortType));

    /// <inheritdoc/>
    public IReadOnlyList<string> Devices => [];

    /// <inheritdoc/>
    public IReadOnlyList<string> InputDevices => [];

    /// <summary>
    /// Opens the sound; null, with the reason, when iOS gives none. There is no device to name.
    /// </summary>
    public static IAudioOutput? TryOpen(int sampleRate, Action<float[], int> fill, string? deviceName, out string? error)
    {
        // The category that the ring switch and the lock screen mute.
        error = AVAudioSession.SharedInstance().SetCategory(AVAudioSessionCategory.SoloAmbient)?.LocalizedDescription;
        if (error is not null) return null;

        try
        {
            return new PhoneAudio(sampleRate, fill);
        }
        catch (Exception e) when (e is AudioQueueException or InvalidOperationException)
        {
            error = e.Message;
            return null;
        }
    }

    /// <summary>
    /// Nothing: iOS chooses the output.
    /// </summary>
    public void UseDevice(string? deviceName)
    {
    }

    /// <summary>
    /// Stops the sound and closes the queue.
    /// </summary>
    public void Dispose()
    {
        foreach (NSObject observer in _observers) observer.Dispose();

        lock (_lock) CloseQueue();
    }

    #region The queue

    /// <summary>
    /// A new queue with its buffers filled, not started.
    /// </summary>
    private OutputAudioQueue OpenQueue()
    {
        OutputAudioQueue queue = new(new AudioStreamBasicDescription(AudioFormatType.LinearPCM)
        {
            SampleRate = _sampleRate,
            FormatFlags = AudioFormatFlags.IsFloat | AudioFormatFlags.IsPacked,
            BitsPerChannel = 8 * sizeof(float),
            ChannelsPerFrame = 2,
            FramesPerPacket = 1,
            BytesPerFrame = FrameBytes,
            BytesPerPacket = FrameBytes,
        });
        queue.BufferCompleted += (_, played) => FillNext(queue, played.UnsafeBuffer);

        for (int i = 0; i < Buffers; i++)
        {
            AudioQueueStatus status = queue.AllocateBuffer(AudioOutput.BlockFrames * FrameBytes, out AudioQueueBuffer* buffer);
            if (status != AudioQueueStatus.Ok)
            {
                queue.Dispose();
                throw new InvalidOperationException($"no buffer: {status}");
            }

            FillNext(queue, buffer);
        }

        return queue;
    }

    /// <summary>
    /// Puts the mixer's next block into a buffer and queues it: at the start for each buffer, then on the queue's own thread. A queue that is being
    /// stopped hands its buffers back and refuses new ones.
    /// </summary>
    private void FillNext(OutputAudioQueue queue, AudioQueueBuffer* buffer)
    {
        _blocks.Next(_mix);
        ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(_mix.AsSpan());
        bytes.CopyTo(new Span<byte>((void*)buffer->AudioData, bytes.Length));
        buffer->AudioDataByteSize = (uint)bytes.Length;
        queue.EnqueueBuffer(buffer, []);
    }

    /// <summary>
    /// Stops and frees the queue, if there is one.
    /// </summary>
    private void CloseQueue()
    {
        _playing = false;
        _queue?.Stop(immediate: true);
        _queue?.Dispose();
        _queue = null;
    }

    #endregion

    #region Interruptions

    /// <summary>
    /// The app goes to the background.
    /// </summary>
    private void Leave()
    {
        lock (_lock) _away = true;

        Pause("the app is away");
    }

    /// <summary>
    /// The app is in front again, which also ends an interruption that iOS did not recommend to resume from.
    /// </summary>
    private void Return()
    {
        lock (_lock) _away = false;

        Resume();
    }

    /// <summary>
    /// An interruption is over: plays on only if iOS recommends it.
    /// </summary>
    private void FollowRecommendation(NSNotification notification)
    {
        var context = notification.UserInfo?[AVAudioSession.ResumptionContextKey] as AVAudioSessionResumptionContext;
        if (context?.Recommendation == AVAudioSessionResumptionRecommendation.ShouldResume) Resume();
        else Console.WriteLine("audio     iOS does not recommend to resume");
    }

    /// <summary>
    /// Stops playing until <see cref="Resume"/>.
    /// </summary>
    private void Pause(string reason)
    {
        lock (_lock)
        {
            if (_queue is null || !_playing) return;

            _playing = false;
            Report("pause", _queue.Pause());
            Console.WriteLine($"audio     paused: {reason}");
        }
    }

    /// <summary>
    /// Plays (again), if the queue does not already and the app is not away. When iOS refuses, as during a call, the next notification tries again.
    /// </summary>
    private void Resume()
    {
        lock (_lock)
        {
            if (_queue is null || _playing || _away) return;

            if (AVAudioSession.SharedInstance().SetActive(true) is { } refused)
            {
                Console.Error.WriteLine($"audio     not started: {refused.LocalizedDescription}");
                return;
            }

            AudioQueueStatus status = _queue.Start();
            Report("start", status);
            _playing = status == AudioQueueStatus.Ok;
            if (_playing) Console.WriteLine($"audio     playing on {DeviceName}");
        }
    }

    /// <summary>
    /// iOS restarted its audio, which leaves the old queue dead: opens another.
    /// </summary>
    private void Reopen()
    {
        lock (_lock)
        {
            if (_queue is null) return;

            CloseQueue();
            try
            {
                _queue = OpenQueue();
            }
            catch (Exception e) when (e is AudioQueueException or InvalidOperationException)
            {
                Console.Error.WriteLine($"audio     lost: {e.Message}");
            }
        }

        Resume();
    }

    /// <summary>
    /// Logs a queue call that failed.
    /// </summary>
    private static void Report(string call, AudioQueueStatus status)
    {
        if (status != AudioQueueStatus.Ok) Console.Error.WriteLine($"audio     {call} failed: {status}");
    }

    #endregion
}
