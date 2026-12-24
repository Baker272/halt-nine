#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Cases
{
    [Flags]
    internal enum DeskTools : byte
    {
        None = 0,
        Scale = 1,
        Bag = 2,
        XRay = 4,
        PryBar = 8,
        All = Scale | Bag | XRay | PryBar,
    }

    /// <summary>
    /// What every case on a train is measured against. It is fixed at Dawn, so nothing that happens
    /// later in the day can make a fair case unfair.
    /// </summary>
    internal sealed class DeskContext
    {
        public DeskContext(DeskTools tools, IReadOnlyList<Fact> rulebook)
        {
            Tools = tools;
            Rulebook = rulebook;
        }

        public static DeskContext Empty => new DeskContext(DeskTools.None, Array.Empty<Fact>());

        public DeskTools Tools { get; }

        /// <summary>The line at place n has the reference Rulebook[n].</summary>
        public IReadOnlyList<Fact> Rulebook { get; }

        public void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Tools);
            FactList.Write(writer, Rulebook);
        }

        public static DeskContext Read(StateReader reader)
        {
            var tools = (DeskTools)reader.ReadByte();
            if ((tools & ~DeskTools.All) != 0)
            {
                throw new DataFormatException("Unknown tools.");
            }

            return new DeskContext(tools, FactList.Read(reader));
        }
    }
}
