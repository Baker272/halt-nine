#nullable enable
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Rules;
using Halt.Core.Saves;

namespace Halt.Debugging
{
    /// <summary>A target without a screen or saves, for the terminal and for tests.</summary>
    public sealed class DebugRuns : IDebugTarget
    {
        private readonly GameRules _rules;
        private readonly GameSession _real;
        private GameSession? _debug;

        public DebugRuns(GameSession real, GameRules rules)
        {
            _real = real;
            _rules = rules;
            Session = real;
        }

        public GameSession Session { get; private set; }

        public void CopyRun()
        {
            if (!Session.IsDebugRun)
            {
                Open(Session.CopyForDebugging());
            }
        }

        public void StartRun(ulong seed, bool isFirstRun) => Open(GameSession.StartDebugRun(seed, _rules, new RunOptions(isFirstRun)));

        public bool ReturnToRealRun()
        {
            bool wasDebugRun = Session.IsDebugRun;
            Session = _real;
            return wasDebugRun;
        }

        public bool OpenLastDebugRun()
        {
            if (_debug == null)
            {
                return false;
            }

            Session = _debug;
            return true;
        }

        public CommandResult Do(Command command) => Session.Execute(command);

        private void Open(GameSession session)
        {
            _debug = session;
            Session = session;
        }
    }
}
