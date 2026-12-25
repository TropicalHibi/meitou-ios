using Meitou.Ios.Display;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that the game thread stands still while the app is away (<see cref="BackgroundGate"/>), and that leaving does not wait for ever for a game
/// that does not stop, or at all for one that has ended.
/// </summary>
internal static class BackgroundChecks
{
    /// <summary>
    /// How often the app leaves and returns.
    /// </summary>
    private const int Rounds = 2000;

    /// <summary>
    /// How long a stop may take before the check fails.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Runs the three checks.
    /// </summary>
    public static void Run(CheckLog log)
    {
        LeavesAndReturns();
        GivesUpOnABusyGame();
        DoesNotWaitForAnEndedGame();
        log.Write("  left and returned " + Rounds + " times");
    }

    /// <summary>
    /// A loop draws while the app leaves and returns: its GPU work is handed over before it is held, and nothing is drawn meanwhile.
    /// </summary>
    private static void LeavesAndReturns()
    {
        BackgroundGate gate = new();
        long frames = 0, handedOver = 0;
        bool stop = false;
        Thread game = new(() =>
        {
            while (!Volatile.Read(ref stop))
            {
                gate.Pass(() => Interlocked.Increment(ref handedOver));
                Interlocked.Increment(ref frames);
            }
        })
        {
            IsBackground = true,
            Name = "Background check",
        };
        game.Start();

        try
        {
            for (int round = 1; round <= Rounds; round++)
            {
                EngineChecks.Require(gate.Close(Patience), "The game did not stop in round " + round + ".");
                RequireStill(round, () => Interlocked.Read(ref frames), () => Interlocked.Read(ref handedOver));
                gate.Open();
            }
        }
        finally
        {
            Volatile.Write(ref stop, true);
            gate.Open();
            game.Join();
        }
    }

    /// <summary>
    /// Fails when a frame is drawn while the app is away, or the GPU work was never handed over.
    /// </summary>
    private static void RequireStill(int round, Func<long> frames, Func<long> handedOver)
    {
        long before = frames();
        if (round % 100 == 0) Thread.Sleep(1);
        else Thread.Yield();

        EngineChecks.Require(frames() == before, "A frame was drawn while the app was away, in round " + round + ".");
        EngineChecks.Require(handedOver() > 0, "The GPU work was not handed over.");
    }

    /// <summary>
    /// A game that never reaches the gate does not hold the main thread longer than allowed.
    /// </summary>
    private static void GivesUpOnABusyGame()
    {
        BackgroundGate gate = new();
        EngineChecks.Require(!gate.Close(TimeSpan.FromMilliseconds(20)), "The gate says a game stopped that is not there.");
        EngineChecks.Require(gate.IsClosed, "The gate is open although the app is away.");
    }

    /// <summary>
    /// A game thread that ends while the app waits for it, or has ended before, does not hold the main thread.
    /// </summary>
    private static void DoesNotWaitForAnEndedGame()
    {
        BackgroundGate gate = new();
        Thread game = new(gate.End) { IsBackground = true, Name = "Background check" };
        game.Start();
        EngineChecks.Require(gate.Close(Patience), "The app waited for a game that ended.");

        gate.Open();
        EngineChecks.Require(gate.Close(TimeSpan.Zero), "The app waited for a game that had ended before.");
    }
}
