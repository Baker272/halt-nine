#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Serialization;
using HaltNine.Voxel.Bodies;

namespace HaltNine.Booth
{
    /// <summary>
    /// What the player has open, picked up or chosen. The rules know nothing about it. It is saved
    /// beside the run, so that opening the app goes back to the same spot. Losing it costs a tap or two.
    /// </summary>
    internal sealed class ViewState
    {
        private const byte Layout = 2;
        private const int SmallestPiece = 32;
        private const int SmallestPaper = 20;

        /// <summary>Which page lies on top. See <see cref="Pages"/>.</summary>
        public string Page { get; set; } = "";

        /// <summary>On a closed phone the open page is folded away, and only its tabs are left.</summary>
        public bool IsFolded { get; set; }

        public FactRef? First { get; set; }

        public FactRef? Second { get; set; }

        /// <summary>The thread between the two facts was tied just now. Not saved.</summary>
        public bool ThreadIsNew { get; set; }

        /// <summary>The stamp in the player's hand.</summary>
        public Verdict? Stamp { get; set; }

        /// <summary>The player wants to send the train off with people still waiting, and was asked once. Not saved.</summary>
        public bool IsSendingTrain { get; set; }

        /// <summary>The pry bar is in the player's hand.</summary>
        public bool IsPrying { get; set; }

        /// <summary>How many of today's results the player has put away.</summary>
        public int ResultsSeen { get; set; }

        /// <summary>The middle of the slices shown on the plate, in thousandths of the depth. -1 shows all.</summary>
        public int Slice { get; set; } = -1;

        /// <summary>The piece of Evidence in the player's hand.</summary>
        public int? Evidence { get; set; }

        public Suit Suit { get; set; } = Suit.Paper;

        /// <summary>Where the passenger's papers lay when everything was still, or null.</summary>
        public IReadOnlyList<LyingPaper>? Papers { get; set; }

        /// <summary>Where the pieces of the bag lay when everything was still, or null.</summary>
        public IReadOnlyList<SavedPiece>? Pieces { get; set; }

        /// <summary>The chapters of the rulebook that lie open, by their place. Not saved.</summary>
        public HashSet<int> Chapters { get; } = new HashSet<int> { 0 };

        public bool IsSelected(FactRef fact) => First.Equals(fact) || Second.Equals(fact);

        /// <summary>Picks a fact up or puts it back. A third one takes the place of the second.</summary>
        public void Toggle(FactRef fact)
        {
            if (First.Equals(fact))
            {
                First = Second;
                Second = null;
            }
            else if (Second.Equals(fact))
            {
                Second = null;
            }
            else if (First == null)
            {
                First = fact;
            }
            else
            {
                Second = fact;
            }
        }

        public void LetGo()
        {
            First = null;
            Second = null;
            Stamp = null;
            IsPrying = false;
            IsSendingTrain = false;
        }

        public byte[] ToBytes()
        {
            var writer = new StateWriter();
            writer.WriteByte(Layout);
            writer.WriteString(Page);
            Write(writer, First);
            Write(writer, Second);
            writer.WriteByte((byte)(Stamp ?? 0));
            writer.WriteBool(IsPrying);
            writer.WriteInt(ResultsSeen);
            writer.WriteInt(Slice);
            writer.WriteInt(Evidence ?? -1);
            writer.WriteByte((byte)Suit);
            writer.WriteInt(Papers?.Count ?? 0);
            foreach (LyingPaper paper in Papers ?? new LyingPaper[0])
            {
                writer.WriteInt(paper.Document);
                writer.WriteInt(paper.X);
                writer.WriteInt(paper.Z);
                writer.WriteInt(paper.Turn);
                writer.WriteInt(paper.Order);
            }

            writer.WriteInt(Pieces?.Count ?? 0);
            foreach (SavedPiece piece in Pieces ?? new SavedPiece[0])
            {
                piece.Write(writer);
            }

            writer.WriteBool(IsFolded);
            return writer.ToArray();
        }

        /// <summary>The saved view, or a plain one that counts every result as seen.</summary>
        public static ViewState From(byte[]? saved, Observation now)
        {
            // A kill can come between the save of the run and that of the view, so the newest result is shown again.
            int results = now.Desk.Results.Count;
            bool mayBeNew = (now.Phase == Phase.Train && now.Desk.Passenger == null) ||
                (now.Phase == Phase.Board && now.Board.Stage == BoardStage.Pinning && now.Board.Results.Count == 0);
            var plain = new ViewState { ResultsSeen = mayBeNew ? Math.Max(0, results - 1) : results };
            if (saved == null)
            {
                return plain;
            }

            try
            {
                var reader = new StateReader(saved);
                if (reader.ReadByte() != Layout)
                {
                    return plain;
                }

                var view = new ViewState
                {
                    Page = reader.ReadString(),
                    First = ReadFact(reader),
                    Second = ReadFact(reader),
                };
                byte stamp = reader.ReadByte();
                view.Stamp = stamp == 0 ? (Verdict?)null : (Verdict)stamp;
                view.IsPrying = reader.ReadBool();
                view.ResultsSeen = Math.Max(0, Math.Min(now.Desk.Results.Count, reader.ReadInt()));
                view.Slice = reader.ReadInt();
                int evidence = reader.ReadInt();
                view.Evidence = evidence < 0 || evidence >= now.Flaps.Evidence.Count ? (int?)null : evidence;
                view.Suit = (Suit)reader.ReadByte();
                var papers = new LyingPaper[reader.ReadCount(SmallestPaper)];
                for (int i = 0; i < papers.Length; i++)
                {
                    papers[i] = new LyingPaper(reader.ReadInt(), reader.ReadInt(), reader.ReadInt(), reader.ReadInt(), reader.ReadInt());
                }

                var pieces = new SavedPiece[reader.ReadCount(SmallestPiece)];
                for (int i = 0; i < pieces.Length; i++)
                {
                    pieces[i] = SavedPiece.Read(reader);
                }

                // Views from before the page could fold end here.
                view.IsFolded = reader.Remaining > 0 && reader.ReadBool();
                view.Papers = papers.Length == 0 ? null : papers;
                view.Pieces = pieces.Length == 0 ? null : pieces;
                return view;
            }
            catch (DataFormatException)
            {
                return plain;
            }
        }

        private static void Write(StateWriter writer, FactRef? fact)
        {
            writer.WriteBool(fact != null);
            if (fact is { } known)
            {
                writer.WriteByte((byte)known.Source);
                writer.WriteInt(known.Index);
                writer.WriteByte((byte)known.Field);
            }
        }

        private static FactRef? ReadFact(StateReader reader) => reader.ReadBool()
            ? new FactRef((FactSource)reader.ReadByte(), reader.ReadInt(), (FactField)reader.ReadByte())
            : (FactRef?)null;
    }
}
