#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Halt.Core.Areas;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Xunit;

namespace Halt.Tests
{
    /// <summary>
    /// Saves and rolls depend on these numbers. The list on disk may grow, but a line in it never
    /// changes. That keeps two branches from quietly taking the same number.
    /// </summary>
    public class StoredNumberTests
    {
        private static readonly Type[] StoredEnums =
        {
            typeof(AreaId), typeof(Phase), typeof(Suit), typeof(RollPurpose),
            typeof(BoardStage), typeof(PatternKind), typeof(ScoreStepKind),
        };

        [Fact]
        public void The_numbers_match_the_checked_in_list()
        {
            string[] listed = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "stored-numbers.txt"));
            Assert.Equal(listed, Actual());
        }

        [Fact]
        public void Every_command_number_belongs_to_one_command_and_one_area()
        {
            List<(string Name, ushort Number)> commands = Commands().ToList();
            Assert.Equal(commands.Count, commands.Select(c => c.Number).Distinct().Count());
            Assert.All(commands, c => Assert.True(Enum.IsDefined(typeof(AreaId), (ushort)(c.Number / 100)), c.Name));
        }

        [Fact]
        public void Every_roll_purpose_belongs_to_an_area() =>
            Assert.All(Enum.GetValues<RollPurpose>(), p => Assert.True(Enum.IsDefined(typeof(AreaId), (ushort)((int)p / 100)), p.ToString()));

        private static IEnumerable<string> Actual()
        {
            foreach (Type type in StoredEnums)
            {
                foreach (object value in Enum.GetValues(type))
                {
                    yield return type.Name + "." + value + " " + Convert.ToInt32(value);
                }
            }

            foreach ((string name, ushort number) in Commands().OrderBy(c => c.Number))
            {
                yield return name + " " + number;
            }
        }

        private static IEnumerable<(string Name, ushort Number)> Commands() =>
            typeof(Command).Assembly.GetTypes()
                .Where(t => t.IsSubclassOf(typeof(Command)))
                .Select(t => (t.Name, (ushort)t.GetField("StoredNumber", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!));
    }
}
