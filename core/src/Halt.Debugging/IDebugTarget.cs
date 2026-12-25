#nullable enable
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Saves;

namespace Halt.Debugging
{
    /// <summary>
    /// The game as the console sees it: the scene in Unity, the terminal or a test. The target keeps the
    /// real run and the debug run apart and saves each in its own place.
    /// </summary>
    public interface IDebugTarget
    {
        /// <summary>The run that is open now, real or not.</summary>
        GameSession Session { get; }

        /// <summary>Goes on in a copy of the open run that debug commands may change. Does nothing in a debug run.</summary>
        void CopyRun();

        /// <summary>Begins a debug run from a seed.</summary>
        void StartRun(ulong seed, bool isFirstRun);

        /// <summary>Goes back to the real run as it was left. False when it is open already.</summary>
        bool ReturnToRealRun();

        /// <summary>Opens the last debug run again. False when there is none that works.</summary>
        bool OpenLastDebugRun();

        CommandResult Do(Command command);
    }
}
