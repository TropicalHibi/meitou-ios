using System.Numerics;
using Meitou.Game.Host;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that a long pause, such as an open main menu, does not make the frames slower one by one.
/// </summary>
internal static class PauseChecks
{
    /// <summary>
    /// The frames of a pause: ten seconds at 60 a second.
    /// </summary>
    private const int Frames = 600;

    /// <summary>
    /// A paused world keeps only the last frame's camera view waiting, and the views of other ticks and seats and other commands stay.
    /// </summary>
    public static void Run(CheckLog log)
    {
        using var session = new WorldSession(Vector3.Zero, (-100, -100, 100, 100), (_, _) => 0);
        CommandQueue queue = session.World.Commands;
        long tick = session.CommandTick;

        session.MenuPauseRequested = true;
        queue.Enqueue(View(0, tick) with { Seat = 1 });
        queue.Enqueue(View(0, tick + 1));
        queue.Enqueue(new FocusCommand(Vector3.One) { Tick = tick });

        for (int frame = 1; frame <= Frames; frame++)
        {
            session.AdvanceSimulation(1 / 60.0);
            session.Enqueue(View(frame, session.CommandTick));
        }

        EngineChecks.Require(queue.Count == 4, queue.Count + " commands wait after a pause.");

        IReadOnlyList<SimCommand> due = queue.TakeDue(tick);
        EngineChecks.Require(due.Count == 3 && due.OfType<FocusCommand>().Any(), "The pause lost a command.");
        EngineChecks.Require(due[^1] is CameraViewCommand { Seat: 0, Eye.X: Frames }, "The world does not get the last camera view.");
        EngineChecks.Require(queue.Count == 1, "The next tick's camera view is gone.");
        log.Write("  " + Frames + " paused frames leave one camera view");
    }

    /// <summary>
    /// The camera view of <paramref name="frame"/>, told by its eye.
    /// </summary>
    private static CameraViewCommand View(int frame, long tick) => new(new Vector3(frame, 0, 0), Vector3.UnitZ, 1, 1, 1) { Tick = tick };
}
