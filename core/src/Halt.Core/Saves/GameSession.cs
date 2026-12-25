#nullable enable
using System.Collections.Generic;
using Halt.Core.Areas;
using Halt.Core.Commands;
using Halt.Core.Rules;
using Halt.Core.Serialization;

namespace Halt.Core.Saves
{
    /// <summary>A run in progress plus what is needed to save it. The game talks to this, not to <see cref="Simulation"/>.</summary>
    public sealed partial class GameSession
    {
        private readonly GameRules _rules;
        private readonly Simulation _simulation;
        private byte[] _checkpoint;
        private StateWriter _commands = new StateWriter();
        private int _commandCount;

        private GameSession(Simulation simulation, GameRules rules)
        {
            _simulation = simulation;
            _rules = rules;
            _checkpoint = simulation.TakeSnapshot();
        }

        /// <param name="options">Null for a run like any other. Say here when it is the player's first.</param>
        public static GameSession Start(ulong seed, GameRules rules, RunOptions? options = null) =>
            new GameSession(Simulation.StartRun(seed, rules, options), rules);

        /// <summary>Picks a run up exactly where it was saved, also after the rules or the balance changed.</summary>
        /// <exception cref="SaveException">The save is damaged.</exception>
        public static GameSession Resume(SaveData save, GameRules rules)
        {
            try
            {
                return new GameSession(Simulation.FromSnapshot(save.Snapshot, rules), rules);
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
                AreaList.WriteCommand(_commands, command);
                _commandCount++;
            }

            return result;
        }

        public Observation Observe() => _simulation.Observe();

        public IReadOnlyList<Command> LegalCommands() => _simulation.LegalCommands();

        public ulong StateHash() => _simulation.StateHash();

        /// <summary>Forgets how the run got here, so saves stay small. <see cref="SaveSlot.SaveCheckpoint"/> calls it.</summary>
        internal void Checkpoint()
        {
            _checkpoint = _simulation.TakeSnapshot();
            _commands = new StateWriter();
            _commandCount = 0;
        }

        public SaveData ToSave() => new SaveData(
            Simulation.RulesVersion, _rules.ContentHash, _simulation.TakeSnapshot(), _checkpoint, _commandCount, _commands.ToArray());
    }
}
