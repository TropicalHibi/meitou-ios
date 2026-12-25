using Meitou.Ios.Display;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that the game sends no GPU work while the app is away (<see cref="BackgroundGate"/>), that none of it is lost, and that leaving does not wait for a
/// game that is busy.
/// </summary>
internal static class BackgroundChecks
{
    /// <summary>
    /// How often the app leaves and returns.
    /// </summary>
    private const int Rounds = 2000;

    /// <summary>
    /// The pieces of work of one frame.
    /// </summary>
    private const int WorkPerFrame = 3;

    /// <summary>
    /// The threads that have work while the app is away.
    /// </summary>
    private const int BusyThreads = 3;

    /// <summary>
    /// How long a wait may take before the check fails.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Runs the two checks.
    /// </summary>
    public static void Run(CheckLog log)
    {
        int sent = SendsNothingWhileAway();
        LeavesABusyGame();
        log.Write("  left and returned " + Rounds + " times, " + sent + " pieces of work sent in order");
    }

    /// <summary>
    /// A game draws while the app leaves and returns, often in the middle of a frame. Nothing arrives while the app is away, and in the end all has
    /// arrived, in order. Returns how much.
    /// </summary>
    private static int SendsNothingWhileAway()
    {
        BackgroundGate gate = new();
        List<int> arrived = [];
        int made = 0;
        bool stop = false;
        Thread game = new(() =>
        {
            while (!Volatile.Read(ref stop))
            {
                gate.Pass();
                for (int i = 0; i < WorkPerFrame; i++) gate.Send(made++, arrived.Add);
            }
        })
        {
            IsBackground = true,
            Name = "Background check",
        };
        game.Start();

        try
        {
            for (int round = 1; round <= Rounds; round++) LeaveAndReturn(gate, arrived, round);
        }
        finally
        {
            Volatile.Write(ref stop, true);
            gate.Open();
            game.Join();
        }

        EngineChecks.Require(arrived.Count > 0 && arrived.SequenceEqual(Enumerable.Range(0, made)), "Of " + made + " pieces of work " + arrived.Count
            + " arrived, or not in order.");
        return made;
    }

    /// <summary>
    /// One round away; fails when something arrives meanwhile.
    /// </summary>
    private static void LeaveAndReturn(BackgroundGate gate, List<int> arrived, int round)
    {
        gate.Close();
        EngineChecks.Require(gate.IsClosed, "The gate is open although the app is away.");

        // Read without a lock: nobody may add to it now.
        int before = arrived.Count;
        if (round % 100 == 0) Thread.Sleep(1);
        else Thread.Yield();
        EngineChecks.Require(arrived.Count == before, "Work was sent while the app was away, in round " + round + ".");

        gate.Open();
        if (round % 10 == 0) Thread.Sleep(0);
    }

    /// <summary>
    /// The app leaves while the game loads: that does not wait for it. The work the game then has on several threads waits for the app to be back.
    /// </summary>
    private static void LeavesABusyGame()
    {
        BackgroundGate gate = new();
        gate.Close();

        using CountdownEvent sent = new(BusyThreads);
        Thread[] game = [.. Enumerable.Range(0, BusyThreads).Select(_ => new Thread(() => gate.Send(sent, static done => done.Signal()))
        {
            IsBackground = true,
            Name = "Background check",
        })];
        foreach (Thread thread in game) thread.Start();
        Thread.Sleep(20);
        EngineChecks.Require(sent.CurrentCount == BusyThreads, "Work was sent while the app was away.");

        gate.Open();
        EngineChecks.Require(sent.Wait(Patience), "The work was lost.");
        foreach (Thread thread in game) thread.Join();
    }
}
