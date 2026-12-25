#nullable enable
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Saves;
using Halt.Debugging;
using HaltNine.Booth;

namespace HaltNine.Debugging
{
    /// <summary>Lets the console act on the running scene.</summary>
    internal sealed class DayTarget : IDebugTarget
    {
        private readonly DayScene _day;
        private byte[]? _realView;
        private byte[]? _nextView;
        private bool _hasChanged;

        public DayTarget(DayScene day)
        {
            _day = day;
        }

        public GameSession Session => _day.Run.Session;

        public void CopyRun()
        {
            if (!Session.IsDebugRun)
            {
                _realView = _day.KeepView();
                _day.Run.CopyForDebugging();
            }
        }

        public void StartRun(ulong seed, bool isFirstRun)
        {
            KeepRealView();
            _day.Run.StartDebugRun(seed, isFirstRun);
            Change(null);
        }

        public bool ReturnToRealRun()
        {
            bool isBack = _day.Run.ReturnToRealRun();
            if (isBack)
            {
                Change(_realView);
            }

            return isBack;
        }

        public bool OpenLastDebugRun()
        {
            KeepRealView();
            bool isOpen = _day.Run.OpenLastDebugRun();
            if (isOpen)
            {
                Change(null);
            }

            return isOpen;
        }

        public CommandResult Do(Command command)
        {
            CommandResult result = _day.Run.Do(command);
            if (result.Accepted)
            {
                Change(null);
            }

            return result;
        }

        /// <summary>Draws once for a whole line, however many commands were in it.</summary>
        public void ShowChanges()
        {
            if (_hasChanged)
            {
                _hasChanged = false;
                _day.ShowOpenRun(_nextView);
            }
        }

        private void KeepRealView()
        {
            if (!Session.IsDebugRun)
            {
                _realView = _day.KeepView();
            }
        }

        private void Change(byte[]? view)
        {
            _hasChanged = true;
            _nextView = view;
        }
    }
}
