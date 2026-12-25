#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Serialization;

namespace Halt.Core.Areas
{
    /// <summary>Every area that has rules, in the order they hear about a new phase.</summary>
    internal static class AreaList
    {
        private const int NumbersPerArea = 100;

        public static readonly IReadOnlyList<Area> All = Array.AsReadOnly(new Area[]
        {
            new FlowArea(),
            new DeskArea(),
            new BoardArea(),
#if HALT_DEBUG || UNITY_EDITOR
            new Debugging.DebugArea(),
#endif
        });

        public static Area Of(Command command) =>
            Find(command.Number) ?? throw new InvalidOperationException("No area owns command " + command.Number + ".");

        public static void WriteCommand(StateWriter writer, Command command)
        {
            writer.WriteUShort(command.Number);
            command.WriteFields(writer);
        }

        /// <exception cref="DataFormatException">The command is unknown.</exception>
        public static Command ReadCommand(StateReader reader)
        {
            ushort number = reader.ReadUShort();
            Area area = Find(number) ?? throw new DataFormatException("Unknown command number " + number + ".");
            return area.ReadCommand(number, reader);
        }

        private static Area? Find(ushort commandNumber)
        {
            foreach (Area area in All)
            {
                if ((ushort)area.Id == commandNumber / NumbersPerArea)
                {
                    return area;
                }
            }

            return null;
        }
    }
}
