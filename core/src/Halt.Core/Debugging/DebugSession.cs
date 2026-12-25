#if HALT_DEBUG || UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Debugging;
using Halt.Core.Rules;

// What a test build adds to the classes that hold and save a run.
namespace Halt.Core
{
    public sealed partial class Simulation
    {
        internal bool IsDebugRun => _state.IsDebugRun;

        internal ulong Seed => _state.Seed;

        internal IReadOnlyList<PassengerTruth> Truth() => _state.IsDebugRun
            ? PassengerTruth.OfTrain(_state, _rules)
            : throw new InvalidOperationException("The truth of a real run stays in it.");
    }
}

namespace Halt.Core.Saves
{
    public sealed partial class GameSession
    {
        /// <summary>True when debug commands may change this run.</summary>
        public bool IsDebugRun => _simulation.IsDebugRun;

        public ulong Seed => _simulation.Seed;

        /// <summary>Everyone on today's train, in their order, with all that is wrong with them.</summary>
        /// <exception cref="InvalidOperationException">This is a real run.</exception>
        public IReadOnlyList<PassengerTruth> Truth() => _simulation.Truth();

        /// <summary>A new debug run.</summary>
        public static GameSession StartDebugRun(ulong seed, GameRules rules, RunOptions? options = null)
        {
            GameSession session = Start(seed, rules, options);
            session.Execute(new StartDebugging());
            return session;
        }

        /// <summary>A copy that debug commands may change. This run stays as it is.</summary>
        public GameSession CopyForDebugging()
        {
            GameSession copy = Resume(ToSave(), _rules);
            if (!copy.IsDebugRun)
            {
                copy.Execute(new StartDebugging());
            }

            return copy;
        }
    }

    public sealed partial class SaveSlot
    {
        /// <summary>Such a slot takes debug runs and nothing else. All others take none.</summary>
        public bool IsForDebugRuns { get; set; }

        partial void KeepRunsApart(GameSession session)
        {
            if (session.IsDebugRun != IsForDebugRuns)
            {
                throw new SaveException(SaveProblem.Damaged, session.IsDebugRun ? "A debug run is not saved as a real one." : "A real run is not saved as a debug run.");
            }
        }
    }
}
#endif
