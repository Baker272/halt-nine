#nullable enable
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
        private StateWriter _commands = new StateWriter();
        private int _commandCount;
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
        /// Picks a run up where it was saved. If the rules or the balance changed since then, the
        /// commands are replayed under the new ones for as long as they are allowed.
        /// </summary>
        /// <exception cref="SaveException">The save cannot be used, or the same rules gave a different result.</exception>
        public static GameSession Resume(SaveData save, GameRules rules)
        {
            bool sameRules = save.RulesVersion == Simulation.RulesVersion && save.ContentHash == rules.ContentHash;
            GameSession session = ResumeSnapshot(save, rules);
            try
            {
                session.Replay(save, mustAllow: sameRules);
            }
            catch (DataFormatException e)
            {
                throw new SaveException(SaveProblem.Damaged, "The saved commands are damaged: " + e.Message, e);
            }

            if (sameRules && session.StateHash() != save.StateHash)
            {
                throw new SaveException(SaveProblem.ReplayMismatch, "The replay did not lead to the saved state.");
            }

            return session;
        }

        /// <summary>Goes back to the last snapshot and drops the commands since. The way out when a replay fails.</summary>
        /// <exception cref="SaveException">The snapshot is damaged.</exception>
        public static GameSession ResumeSnapshot(SaveData save, GameRules rules)
        {
            try
            {
                return new GameSession(Simulation.FromSnapshot(save.Snapshot, rules), save.Snapshot, rules);
            }
            catch (DataFormatException e)
            {
                throw new SaveException(SaveProblem.Damaged, "The saved state is damaged: " + e.Message, e);
            }
        }

        public CommandResult Execute(Command command)
        {
            CommandResult result = _simulation.Execute(command);
            if (result.Accepted)
            {
                CommandCodec.Write(_commands, command);
                _commandCount++;
            }

            return result;
        }

        /// <summary>Starts a fresh snapshot. Call it at phase boundaries so the replay stays short.</summary>
        public void Checkpoint()
        {
            _snapshot = _simulation.TakeSnapshot();
            _commands = new StateWriter();
            _commandCount = 0;
        }

        public ulong StateHash() => _simulation.StateHash();

        public SaveData ToSave() => new SaveData(
            Simulation.RulesVersion, _rules.ContentHash, _snapshot, _commandCount, _commands.ToArray(), StateHash());

        private void Replay(SaveData save, bool mustAllow)
        {
            var reader = new StateReader(save.Commands);
            for (int i = 0; i < save.CommandCount; i++)
            {
                if (Execute(CommandCodec.Read(reader)).Accepted)
                {
                    continue;
                }

                if (mustAllow)
                {
                    throw new SaveException(SaveProblem.ReplayMismatch, "A saved command is no longer allowed.");
                }

                return;
            }

            reader.ExpectEnd();
        }
    }
}
