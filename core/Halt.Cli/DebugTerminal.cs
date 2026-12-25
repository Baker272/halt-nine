#if HALT_DEBUG
#nullable enable
using System;
using Halt.Content;
using Halt.Core.Saves;
using Halt.Debugging;

namespace Halt.Cli
{
    /// <summary>The debug console of the game in a terminal.</summary>
    internal static class DebugTerminal
    {
        private const ulong Seed = 9;

        /// <param name="lines">Run one after the other until one fails. Without any, lines are read until there are no more.</param>
        public static int Run(GameContent content, string[] lines)
        {
            var target = new DebugRuns(GameSession.Start(Seed, content.Rules), content.Rules);
            var console = new DebugConsole(target, new GameText(content), content.Rules, () => Seed);
            foreach (string line in lines)
            {
                if (!Answer(line))
                {
                    return 1;
                }
            }

            while (lines.Length == 0 && Console.ReadLine() is { } typed && typed.Trim() != "quit")
            {
                Answer(typed);
            }

            return 0;

            bool Answer(string line)
            {
                DebugReply reply = console.Run(line);
                Console.WriteLine(reply.Text);
                return reply.Worked;
            }
        }
    }
}
#endif
