#nullable enable
using System.Collections.Generic;
using Halt.Core.Commands;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;

namespace Halt.Core.Saves
{
    /// <summary>A run in progress plus what is needed to save it. The game talks to this, not to <see cref="Simulation"/>.</summary>
    public sealed class GameSession
    {
        private readonly GameRules _rules;
        private readonly Simulation _simulation;
        private readonly List<Command> _journal = new List<Command>();
        private byte[] _snapshot;

        private GameSession(Simulation simulation, byte[] snapshot, GameRules rules)
        {
            _simulation = simulation;
            _snapshot = snapshot;
            _rules = rules;
        }

        public RunState State => _simulation.State;

        public static GameSession Start(ulong seed, GameRules rules)
        {
            Simulation simulation = Simulation.StartRun(seed, rules);
            return new GameSession(simulation, simulation.TakeSnapshot(), rules);
        }

        /// <summary>
        /// Picks a run up where it was saved. If the balance changed since then, the commands are
        /// replayed under the new numbers for as long as they are allowed.
        /// </summary>
        /// <exception cref="SaveException">The save cannot be used.</exception>
        public static GameSession Resume(SaveData save, GameRules rules)
        {
            bool sameContent = save.ContentHash == rules.ContentHash;
            GameSession session;
            try
            {
                session = new GameSession(Simulation.FromSnapshot(save.Snapshot, rules), save.Snapshot, rules);
            }
            catch (DataFormatException e)
            {
                throw new SaveException(SaveProblem.Damaged, "The saved state is damaged: " + e.Message, e);
            }

            foreach (Command command in save.Journal)
            {
                if (session.Execute(command).Accepted)
                {
                    continue;
                }

                if (sameContent)
                {
                    throw new SaveException(SaveProblem.ReplayMismatch, "A saved command is no longer allowed.");
                }

                break;
            }

            if (sameContent && session.StateHash() != save.StateHash)
            {
                throw new SaveException(SaveProblem.ReplayMismatch, "The replay did not lead to the saved state.");
            }

            return session;
        }

        public CommandResult Execute(Command command)
        {
            CommandResult result = _simulation.Execute(command);
            if (result.Accepted)
            {
                _journal.Add(command);
            }

            return result;
        }

        /// <summary>Starts a fresh snapshot. Call it at phase boundaries so the journal stays short.</summary>
        public void Checkpoint()
        {
            _snapshot = _simulation.TakeSnapshot();
            _journal.Clear();
        }

        public ulong StateHash() => _simulation.StateHash();

        public SaveData ToSave() =>
            new SaveData(_rules.ContentHash, _snapshot, _journal.ToArray(), StateHash());
    }
}
