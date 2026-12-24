#nullable enable
using System;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>
    /// What lies in one cell during a pull. Flaps are named by their place in the
    /// <see cref="FlapStock"/>, whose lists do not change until the pull is scored.
    /// </summary>
    internal readonly struct BoardCell
    {
        private enum Holding : byte
        {
            Nothing = 0,
            PoolFlap = 1,
            Evidence = 2,
        }

        private readonly Holding _holding;
        private readonly int _index;
        private readonly Suit _filedUnder;

        private BoardCell(Holding holding, int index, bool isLocked, Suit filedUnder)
        {
            _holding = holding;
            _index = index;
            IsLocked = isLocked;
            _filedUnder = filedUnder;
        }

        public static BoardCell Empty => default;

        public bool IsEmpty => _holding == Holding.Nothing;

        public bool IsLocked { get; }

        public int? PoolIndex => _holding == Holding.PoolFlap ? _index : (int?)null;

        public int? EvidenceIndex => _holding == Holding.Evidence ? _index : (int?)null;

        /// <summary>True when a re-flip leaves this cell alone.</summary>
        public bool StaysPut => IsLocked || _holding == Holding.Evidence;

        public static BoardCell FromPool(int index) => new BoardCell(Holding.PoolFlap, index, false, default);

        public static BoardCell Pinned(int evidenceIndex, Suit filedUnder) =>
            new BoardCell(Holding.Evidence, evidenceIndex, false, filedUnder);

        public BoardCell WithLock(bool locked) => new BoardCell(_holding, _index, locked, _filedUnder);

        /// <summary>The suit and value that count on the Board.</summary>
        public CellFlap Show(FlapStock flaps, BoardRules rules)
        {
            switch (_holding)
            {
                case Holding.PoolFlap:
                    return new CellFlap(flaps.Pool[_index], false);
                case Holding.Evidence:
                    Flap evidence = flaps.Evidence[_index];
                    int bonus = evidence.Suit == _filedUnder ? rules.TrueSuitBonus : 0;
                    return new CellFlap(new Flap(_filedUnder, (int)Math.Min((long)evidence.Value + bonus, int.MaxValue)), true);
                default:
                    return new CellFlap(null, false);
            }
        }

        public void Write(StateWriter writer)
        {
            writer.WriteByte((byte)_holding);
            switch (_holding)
            {
                case Holding.PoolFlap:
                    writer.WriteInt(_index);
                    writer.WriteBool(IsLocked);
                    break;
                case Holding.Evidence:
                    writer.WriteInt(_index);
                    writer.WriteByte((byte)_filedUnder);
                    break;
            }
        }

        public static BoardCell Read(StateReader reader, FlapStock flaps)
        {
            switch ((Holding)reader.ReadByte())
            {
                case Holding.Nothing:
                    return Empty;
                case Holding.PoolFlap:
                    return FromPool(ReadIndex(reader, flaps.Pool.Count)).WithLock(reader.ReadBool());
                case Holding.Evidence:
                    int index = ReadIndex(reader, flaps.Evidence.Count);
                    var suit = (Suit)reader.ReadByte();
                    if (!BoardArea.CanFileUnder(suit))
                    {
                        throw new DataFormatException("Evidence is filed under no suit.");
                    }

                    return Pinned(index, suit);
                default:
                    throw new DataFormatException("A cell holds something unknown.");
            }
        }

        private static int ReadIndex(StateReader reader, int count)
        {
            int index = reader.ReadInt();
            if (index < 0 || index >= count)
            {
                throw new DataFormatException("A cell holds a flap that does not exist.");
            }

            return index;
        }
    }
}
