#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Commands
{
    internal static class CommandCodec
    {
        public static void Write(StateWriter writer, Command command)
        {
            writer.WriteUShort((ushort)command.Kind);
            command.WriteFields(writer);
        }

        public static Command Read(StateReader reader)
        {
            var kind = (CommandKind)reader.ReadUShort();
            switch (kind)
            {
                case CommandKind.CallNextPassenger:
                    return new CallNextPassenger();
                default:
                    throw new DataFormatException("Unknown command number " + (ushort)kind + ".");
            }
        }
    }
}
