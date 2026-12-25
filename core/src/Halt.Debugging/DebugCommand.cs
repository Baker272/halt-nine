#nullable enable
using System;
using System.Collections.Generic;

namespace Halt.Debugging
{
    /// <summary>One word that the console understands.</summary>
    public sealed class DebugCommand
    {
        /// <param name="arguments">For the help, such as "[day] [phase]". Empty when there are none.</param>
        public DebugCommand(string name, string arguments, string help, Func<IReadOnlyList<string>, DebugReply> run)
        {
            Name = name;
            Arguments = arguments;
            Help = help;
            Run = run;
        }

        public string Name { get; }

        public string Arguments { get; }

        public string Help { get; }

        public Func<IReadOnlyList<string>, DebugReply> Run { get; }
    }
}
