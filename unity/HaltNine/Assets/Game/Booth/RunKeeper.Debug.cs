#if HALT_DEBUG || UNITY_EDITOR
#nullable enable
using Halt.Core;
using Halt.Core.Debugging;
using Halt.Core.Saves;

namespace HaltNine.Booth
{
    // The debug run beside the real one. The game always starts with the real one.
    internal sealed partial class RunKeeper
    {
        private const string DebugSlotName = "debug-run";

        private GameSession? _realSession;

        public GameSession Session => _session;

        /// <summary>Goes on in a copy. The real run waits as it is.</summary>
        public void CopyForDebugging()
        {
            if (!_session.IsDebugRun)
            {
                OpenDebugRun(_session.CopyForDebugging());
            }
        }

        public void StartDebugRun(ulong seed, bool isFirstRun) => OpenDebugRun(GameSession.StartDebugRun(seed, _rules, new RunOptions(isFirstRun)));

        /// <summary>False when no debug run was saved, or none that works.</summary>
        public bool OpenLastDebugRun()
        {
            try
            {
                if (DebugSlot().Load(_rules) is { } loaded)
                {
                    OpenDebugRun(loaded.Session);
                    return true;
                }
            }
            catch (SaveException)
            {
                // Old debug runs are worth nothing.
            }

            return false;
        }

        /// <summary>False when the real run is open already.</summary>
        public bool ReturnToRealRun()
        {
            if (_isReal)
            {
                return false;
            }

            _isReal = true;
            _slot = new SaveSlot(_storage, SlotName);
            _session = _realSession!;
            Now = _session.Observe();
            return true;
        }

        partial void KeepDebugging()
        {
            if (!_isReal)
            {
                _session.Execute(new StartDebugging());
            }
        }

        private SaveSlot DebugSlot() => new SaveSlot(_storage, DebugSlotName) { IsForDebugRuns = true };

        private void OpenDebugRun(GameSession session)
        {
            if (_isReal)
            {
                _realSession = _session;
                _isReal = false;
            }

            _slot = DebugSlot();
            _session = session;
            _slot.SaveCheckpoint(_session);
            Now = _session.Observe();
        }
    }
}
#endif
