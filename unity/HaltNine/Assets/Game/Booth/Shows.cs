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
        private const float FirstFlapSeconds = 0.18f;
        private const float FastestFlapSeconds = 0.06f;
        private const float FasterEachFlap = 0.9f;
        private const float SealSeconds = 0.36f;
        private const float LastSeconds = 0.75f;
        private const int OverloadTimes = 3;

        /// <summary>The count holds its breath where the Duty is reached, and hurries through the rest.</summary>
        private const float CrossingSeconds = 0.12f;
        private const float AfterCrossing = 0.6f;

        /// <summary>A pull below this part of the Duty did little. It is over soon and sounds small.</summary>
        private const int SmallPart = 8;
        private const float SmallSeconds = 0.8f;
        private const float SmallStrength = 0.45f;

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
        private long _before;
        private long _duty;
        private float _pace;
        private float _strength;
        private Outcome _outcome;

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

        /// <summary>What the count-up still has to give away.</summary>
        private enum Outcome
        {
            Nothing,
            Met,
            Missed,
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

        /// <param name="closed">Whether the day's Duty was met, when this pull was the last. It is not told before the count gets there.</param>
        public void Count(PullScored scored, BoardClosed? closed)
        {
            Begin(Kind.Count);
            _booth.Board.ShowScored(scored.Result.Cells);
            _sheet = scored.Result.Sheet;
            _step = 0;
            _flaps = 0;
            _nextStep = 0.25f;
            _duty = scored.Duty;
            _before = scored.Total.Value - scored.Result.Sheet.Total.Value;
            _outcome = closed == null ? Outcome.Nothing : closed.DutyMet ? Outcome.Met : Outcome.Missed;
            bool isSmall = scored.Result.Sheet.Total.Value * SmallPart < _duty && _outcome != Outcome.Met;
            _strength = isSmall ? SmallStrength : 1f;
            _pace = isSmall ? Mathf.Min(1f, SmallSeconds / SecondsOf(_sheet)) : 1f;
            _booth.Board.FillGauge(_before, _duty, atOnce: true);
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
            if (_running == Kind.Count)
            {
                _booth.Board.FillGauge(_before + _sheet!.Total.Value, _duty, atOnce: false);
                TellOutcome();
            }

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
            _foley.Counted(step, _flaps, _strength);
            _screen.ShowCount(_words.Game.Describe(step).ToString(), _words.Game.Maths(step));
            bool isFlap = step.Kind == ScoreStepKind.Flap;
            _flaps += isFlap ? 1 : 0;
            _nextStep = SecondsOf(step, _flaps) * _pace;
            long soFar = _before + step.TotalAfter.Value;
            _booth.Board.FillGauge(soFar, _duty, atOnce: false);
            if (_outcome == Outcome.Met && soFar >= _duty)
            {
                TellOutcome();
                _booth.DutyReached();
                _nextStep += Options.ReducedMotion ? 0f : CrossingSeconds;
                _pace = AfterCrossing;
            }

            if (_step == steps.Count)
            {
                _nextStep = Mathf.Max(_nextStep, LastSeconds * (_strength < 1f ? SmallStrength : 1f));
                if (_overloads)
                {
                    _booth.Overload();
                    _foley.Overload();
                }
            }
        }

        /// <summary>Says once how the day at the Board ended.</summary>
        private void TellOutcome()
        {
            if (_outcome != Outcome.Nothing)
            {
                _foley.DutyDecided(_outcome == Outcome.Met);
                _outcome = Outcome.Nothing;
            }
        }

        private static float SecondsOf(ScoreSheet sheet)
        {
            float seconds = 0f;
            int flaps = 0;
            foreach (ScoreStep step in sheet.Steps)
            {
                flaps += step.Kind == ScoreStepKind.Flap ? 1 : 0;
                seconds += SecondsOf(step, flaps);
            }

            return Mathf.Max(seconds, 0.01f);
        }

        /// <param name="flaps">How many flaps have been counted, this one with them. Each is a little faster than the last.</param>
        private static float SecondsOf(ScoreStep step, int flaps) => step.Kind switch
        {
            ScoreStepKind.Pattern => PatternSeconds,
            ScoreStepKind.Flap => Mathf.Max(FastestFlapSeconds, FirstFlapSeconds * Mathf.Pow(FasterEachFlap, flaps - 1)),
            _ => SealSeconds,
        };
    }
}
