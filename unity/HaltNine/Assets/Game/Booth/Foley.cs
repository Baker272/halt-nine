#nullable enable
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Voxels;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>
    /// Decides what is heard and felt in the hand, and when. Nothing here is the only sign of anything:
    /// whatever makes a sound can be seen as well.
    /// </summary>
    internal sealed class Foley
    {
        private readonly Sounds _sounds;
        private readonly BoothSet _booth;
        private readonly MaterialTable _materials;

        public Foley(Sounds sounds, BoothSet booth, MaterialTable materials)
        {
            _sounds = sounds;
            _booth = booth;
            _materials = materials;
            booth.Bag.Hit += BagLanded;
            booth.Bag.LidDown += () => _sounds.Play("bag.set_light", 0.5f);
            booth.Weighed += kilograms =>
            {
                _sounds.Play("scale.sink");
                _sounds.Play("bag.set_heavy", Mathf.Clamp(kilograms / 22f, 0.25f, 0.9f));
                _sounds.Play("scale.settle", 1f, after: 0.45f);
                Haptics.Play(kilograms > 14f ? Pulse.Thump : Pulse.Click);
            };
            booth.Papers.Slid += speed => _sounds.Play(speed > 0.55f ? "paper.flick" : "paper.slide", Mathf.Clamp(speed, 0.4f, 1f));
            booth.Struck += StampLanded;
            booth.Board.Passed += landed => _sounds.Play("board.flap", 0.7f, step: landed * 23 / BoardGrid.Cells);
            booth.Board.Landed += _ =>
            {
                _sounds.Play("board.flap_land");
                Haptics.Play(Pulse.Tick);
            };
            booth.Board.Hesitated += () => _sounds.Play("board.hesitate");
        }

        /// <summary>What goes on in the background, from the state alone.</summary>
        public void SetRoom(Observation now, ViewState view)
        {
            bool isBoard = now.Phase == Phase.Board;
            _sounds.Loop("room.stove", 1f);
            _sounds.Loop("room.rail", 1f);
            _sounds.Loop("room.wind", now.Phase == Phase.Train ? 1f : 0.6f);
            _sounds.Loop("room.lamp", 1f);
            _sounds.Loop("plate.hum", now.Phase == Phase.Train && view.Page == Pages.Plate && now.Desk.Passenger?.Plate != null ? 1f : 0f);
            _sounds.Loop("music.strings", now.Phase == Phase.Train ? 0.8f : 0.6f);
            _sounds.Loop("music.harmonium", isBoard || now.Phase == Phase.DayOver ? 1f : 0f);
            _sounds.Loop("music.wood", isBoard && now.Board.Results.Count > 0 ? 1f : 0f);
        }

        public void Follow(GameEvent happened)
        {
            switch (happened)
            {
                case PhaseStarted { Phase: Phase.Train }:
                    _sounds.Play("room.bell");
                    _sounds.Play("train.arriving");
                    break;
                case PhaseStarted { Phase: Phase.Board }:
                    _sounds.Play("train.leaving");
                    break;
                case SealTaken _:
                    _sounds.Play("board.seal");
                    break;
                case BagOpened _:
                    _sounds.Play("bag.latch");
                    _sounds.Play("bag.latch", 1f, after: 0.09f);
                    _sounds.Play("bag.open", 1f, after: 0.12f);
                    Haptics.Play(Pulse.Click);
                    break;
                case XRayTaken _:
                    _sounds.Play("plate.slide");
                    _sounds.Play("plate.clunk", 1f, after: 0.35f);
                    break;
                case BagWasCut cut:
                    CutOpened(cut);
                    break;
                case QuestionAnswered _:
                    _sounds.Play("paper.stack", 0.7f);
                    break;
                case CitationsChanged _:
                    _sounds.Play("paper.stack");
                    Haptics.Play(Pulse.Click);
                    break;
                case FlapsFlipped { Cost: > 0 }:
                    _sounds.Play("train.steam", 0.5f);
                    break;
                case EvidencePinned _:
                    _sounds.Play("board.flap_land");
                    Haptics.Play(Pulse.Click);
                    break;
                case EvidenceUnpinned _:
                case EvidenceFiled _:
                    _sounds.Play("board.flap_land", 0.7f);
                    break;
                case LockChanged _:
                    _sounds.Play("lever.notch", 0.4f);
                    Haptics.Play(Pulse.Tick);
                    break;
            }
        }

        /// <summary>The flaps changed without a wave, because the player wants less motion.</summary>
        public void FlapsChanged(int cells)
        {
            const int Most = 5;
            for (int i = 0; i < Mathf.Min(cells, Most); i++)
            {
                _sounds.Play("board.flap_land", 0.8f, after: i * 0.05f);
            }

            Haptics.Play(Pulse.Click);
        }

        /// <summary>
        /// Something flat was tapped. What moves something in the booth has a sound of its own and gets none here.
        /// </summary>
        public void Tapped(VisualElement what)
        {
            if (what.ClassListContains("tab"))
            {
                _sounds.Play("paper.slide", 0.6f);
            }
            else if (!what.ClassListContains("tool") && !what.ClassListContains("stamp") && !what.ClassListContains("main"))
            {
                _sounds.Play(Sounds.Tap);
            }
        }

        public void StampRaised() => _sounds.Play("stamp.windup");

        public void ThreadPulled()
        {
            _sounds.Play("thread.link");
            Haptics.Play(Pulse.Tick);
        }

        /// <summary>How far the lever is pulled, 0 to 1. 0 lets the strain fade.</summary>
        public void LeverStrains(float pull) => _sounds.Loop("lever.strain", pull);

        public void LeverPassedNotch()
        {
            _sounds.Loop("lever.strain", 0f);
            _sounds.Play("lever.notch");
            _sounds.Play("lever.snap", 1f, after: 0.18f);
            Haptics.Play(Pulse.Thump);
        }

        /// <summary>One step of the count-up.</summary>
        /// <param name="strength">From 0 to 1. A pull that did little sounds small.</param>
        public void Counted(ScoreStep step, int flapsSoFar, float strength)
        {
            switch (step.Kind)
            {
                case ScoreStepKind.Pattern:
                    _sounds.Play(SoundOf(step.Pattern!.Value), strength);
                    break;
                case ScoreStepKind.Seal:
                    _sounds.Play("board.seal", strength);
                    Haptics.Play(Pulse.Click);
                    break;
                case ScoreStepKind.Multiplier:
                    _sounds.Play("board.seal", strength);
                    _sounds.Play("board.multiplier", strength, after: 0.08f);
                    Haptics.Play(Pulse.Thump);
                    break;
                default:
                    _sounds.Play("board.count", strength, step: flapsSoFar);
                    Haptics.Play(Pulse.Tick);
                    break;
            }
        }

        /// <summary>The count has reached the line, or the last pull ended below it.</summary>
        public void DutyDecided(bool isMet)
        {
            _sounds.Play(isMet ? "board.duty_met" : "board.duty_missed");
            if (isMet)
            {
                _sounds.Play("train.steam", 1f, after: 0.35f);
                Haptics.Play(Pulse.Thump);
            }
        }

        public void Overload() => _sounds.Play("board.overload");

        public void Skip() => _sounds.ForgetLater();

        private static string SoundOf(PatternKind pattern) => pattern switch
        {
            PatternKind.Trio or PatternKind.Stack or PatternKind.Slant => "board.pattern_small",
            PatternKind.Quad or PatternKind.CleanSheet => "board.pattern_medium",
            _ => "board.pattern_large",
        };

        private void BagLanded(float strength)
        {
            // Light and heavy are two sounds of the same thing. The mix follows what is known of the weight.
            float heavy = Mathf.Clamp01((_booth.Bag.Kilograms - 4f) / 14f);
            _sounds.Play("bag.set_heavy", strength * heavy);
            _sounds.Play("bag.set_light", strength * (1f - heavy));
            Haptics.Play(strength > 0.4f ? Pulse.Thump : Pulse.Tick);
        }

        private void StampLanded(Verdict verdict)
        {
            _sounds.Play("stamp." + verdict.ToString().ToLowerInvariant());
            _sounds.Play("stamp.ink", 1f, after: 0.22f);
            Haptics.Play(Pulse.Thump);
            if (verdict == Verdict.Seal)
            {
                _sounds.Play("room.bell", 1f, after: 0.7f);
            }
        }

        /// <summary>The bar goes in, and then the pieces come down with the sound of what they are made of.</summary>
        private void CutOpened(BagWasCut cut)
        {
            _sounds.Play("pry.bar");
            Haptics.Play(Pulse.Thump);
            VoxelVolume pieces = cut.Pieces;
            var counts = new int[256];
            for (int z = 0; z < pieces.SizeZ; z++)
            {
                for (int y = 0; y < pieces.SizeY; y++)
                {
                    foreach (byte voxel in pieces.Row(y, z))
                    {
                        counts[voxel]++;
                    }
                }
            }

            counts[VoxelVolume.Air] = 0;
            int[] most = Enumerable.Range(0, counts.Length).Where(id => counts[id] > 0).OrderByDescending(id => counts[id]).Take(2).ToArray();
            for (int i = 0; i < 4 && most.Length > 0; i++)
            {
                _sounds.Play("fall." + _materials[(byte)most[i % most.Length]].SoundSet, 0.8f - (i * 0.15f), after: 0.4f + (i * 0.11f), cents: i * -40f);
            }
        }
    }
}
