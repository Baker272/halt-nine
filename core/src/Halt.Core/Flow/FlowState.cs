#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Flow
{
    /// <summary>
    /// The day and the phase. Phases are a stack, so that a phone call or a walk down the line can
    /// sit on top of the phase it interrupts and be saved in the middle.
    /// </summary>
    internal sealed class FlowState
    {
        /// <summary>Raise this whenever <see cref="Write"/> changes, even when the size stays the same.</summary>
        public const ushort LayoutVersion = 1;

        private const int DeepestStack = 8;

        private readonly List<Phase> _phases;

        private FlowState(int day, List<Phase> phases)
        {
            Day = day;
            _phases = phases;
        }

        /// <summary>From 1 to <see cref="RunLayout.Days"/>.</summary>
        public int Day { get; set; }

        public int Circuit => RunLayout.CircuitOfDay(Day);

        public Phase Phase
        {
            get => _phases[_phases.Count - 1];
            set => _phases[_phases.Count - 1] = value;
        }

        public static FlowState New() => new FlowState(1, new List<Phase> { Phase.Dawn });

        public void Write(StateWriter writer)
        {
            writer.WriteInt(Day);
            writer.WriteInt(_phases.Count);
            foreach (Phase phase in _phases)
            {
                writer.WriteUShort((ushort)phase);
            }
        }

        public static FlowState Read(StateReader reader)
        {
            int day = reader.ReadInt();
            int count = reader.ReadCount(sizeof(ushort));
            if (day < 1 || day > RunLayout.Days || count < 1 || count > DeepestStack)
            {
                throw new DataFormatException("The day or the phase is impossible.");
            }

            var phases = new List<Phase>(count);
            for (int i = 0; i < count; i++)
            {
                var phase = (Phase)reader.ReadUShort();
                if (phase < Phase.Dawn || phase > Phase.RunOver)
                {
                    throw new DataFormatException("Unknown phase " + (ushort)phase + ".");
                }

                phases.Add(phase);
            }

            return new FlowState(day, phases);
        }
    }
}
