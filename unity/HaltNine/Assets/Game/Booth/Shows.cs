#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The moments that take their time: the stamp, the wave of flaps and the count-up. The rules are
    /// long done when one starts, and it only holds back the new picture. Skipping it, by a tap or a
    /// kill, ends in the same picture.
    /// </summary>
    internal sealed class Shows
    {
        private const float PatternSeconds = 0.42f;
        private const float FlapSeconds = 0.15f;
        private const float SealSeconds = 0.36f;
        private const float LastSeconds = 0.75f;
        private const int OverloadTimes = 3;

        private readonly BoothSet _booth;
        private readonly BoothScreen _screen;
        private readonly Foley _foley;
        private readonly Words _words;
        private readonly Action _drawPanels;
        private readonly Action _drawAll;
        private Kind _running;
        private bool _panelsWait;
        private ScoreSheet? _sheet;
        private int _step;
        private int _flaps;
        private float _nextStep;
        private bool _overloads;

        public Shows(BoothSet booth, BoothScreen screen, Foley foley, Words words, Action drawPanels, Action drawAll)
        {
            _booth = booth;
            _screen = screen;
            _foley = foley;
            _words = words;
            _drawPanels = drawPanels;
            _drawAll = drawAll;
            booth.Struck += _ => ShowPanels();
            booth.Board.WaveDone += () =>
            {
                if (_running == Kind.Wave)
                {
                    End();
                }
            };
        }

        private enum Kind
        {
            None,
            Stamp,
            Wave,
            Count,
        }

        public bool IsRunning => _running != Kind.None;

        /// <summary>The Board stays in the picture until its maths is done, also when the phase is over.</summary>
        public bool IsAtTheBoard => _running == Kind.Wave || _running == Kind.Count;

        public void Stamp(Verdict verdict)
        {
            Begin(Kind.Stamp);
            _booth.StrikeWith(verdict);
        }

        public void Wave(FlapsFlipped flipped, BoardView board)
        {
            Begin(Kind.Wave);
            _booth.Board.StartWave(flipped.Cells, board);
            if (!_booth.Board.IsWaving)
            {
                End();
            }
        }

        public void Count(PullScored scored)
        {
            Begin(Kind.Count);
            _booth.Board.ShowScored(scored.Result.Cells);
            _sheet = scored.Result.Sheet;
            _step = 0;
            _flaps = 0;
            _nextStep = 0.25f;
            _overloads = scored.Total.Value >= scored.Duty * OverloadTimes && scored.Total.Value - scored.Result.Sheet.Total.Value < scored.Duty * OverloadTimes;
        }

        public void Tick(float seconds)
        {
            if (_running == Kind.Stamp && !_booth.IsStriking)
            {
                End();
            }
            else if (_running == Kind.Count)
            {
                _nextStep -= seconds;
                if (_nextStep <= 0f)
                {
                    CountOn();
                }
            }
        }

        /// <summary>Ends whatever runs, in the picture it would have ended in.</summary>
        public void Skip()
        {
            if (IsRunning)
            {
                _foley.Skip();
                End();
            }
        }

        private void Begin(Kind kind)
        {
            _running = kind;
            _panelsWait = true;
        }

        private void End()
        {
            _running = Kind.None;
            _sheet = null;
            _screen.ShowCount(null, "");
            _booth.Board.EndWave();
            ShowPanels();
            _drawAll();
        }

        private void ShowPanels()
        {
            if (_panelsWait)
            {
                _panelsWait = false;
                _drawPanels();
            }
        }

        private void CountOn()
        {
            IReadOnlyList<ScoreStep> steps = _sheet!.Steps;
            if (_step == steps.Count)
            {
                End();
                return;
            }

            ScoreStep step = steps[_step++];
            _booth.Board.Count(step.Cells, step.Kind == ScoreStepKind.Pattern);
            _foley.Counted(step, _flaps);
            _screen.ShowCount(_words.Game.Describe(step).ToString(), _words.Game.Maths(step));
            bool isFlap = step.Kind == ScoreStepKind.Flap;
            _flaps += isFlap ? 1 : 0;
            _nextStep = step.Kind == ScoreStepKind.Pattern ? PatternSeconds : isFlap ? FlapSeconds : SealSeconds;
            if (_step == steps.Count)
            {
                _nextStep = LastSeconds;
                if (_overloads)
                {
                    _booth.Overload();
                    _foley.Overload();
                }
            }
        }
    }
}
