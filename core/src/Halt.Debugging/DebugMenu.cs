#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Content;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Rules;

namespace Halt.Debugging
{
    /// <summary>One button. It does nothing but type its line, so the menu can do no more than the console.</summary>
    public sealed class DebugButton
    {
        public DebugButton(string label, string line)
        {
            Label = label;
            Line = line;
        }

        public string Label { get; }

        public string Line { get; }
    }

    public sealed class DebugGroup
    {
        public DebugGroup(string title, IReadOnlyList<DebugButton> buttons)
        {
            Title = title;
            Buttons = buttons;
        }

        public string Title { get; }

        public IReadOnlyList<DebugButton> Buttons { get; }
    }

    public sealed class DebugTab
    {
        public DebugTab(string title, params DebugGroup[] groups)
        {
            Title = title;
            Groups = groups;
        }

        public string Title { get; }

        public IReadOnlyList<DebugGroup> Groups { get; }
    }

    /// <summary>The buttons of the debug menu, for the screen to draw and for tests to press.</summary>
    public static class DebugMenu
    {
        public static IReadOnlyList<DebugTab> Tabs(GameText text, GameRules rules) => new[]
        {
            new DebugTab(
                "Go to",
                Group("Today", ("Dawn", "jump dawn"), ("Train", "jump train"), ("Board", "jump board"), ("Evening", "jump evening"), ("Next phase", "next")),
                new DebugGroup("Another day", Enumerable.Range(1, RunLayout.Days).Select(day => new DebugButton("Day " + Text(day), "jump " + Text(day))).ToArray()),
                Group("Run", ("New run", "run"), ("First run", "first-run"), ("Last test run", "resume"), ("Back to my run", "leave"), ("End of the run", "jump end"))),
            new DebugTab(
                "Desk",
                Group("Passenger", ("Call next", "call"), ("Skip", "skip"), ("Stamp right", "solve"), ("Show truth", "truth")),
                Group("Train", ("Finish all right", "finish right"), ("Send it off now", "finish")),
                Group("Pressure", ("Empty", "pressure 0"), ("5", "pressure 5"), ("20", "pressure 20"), ("Full", "pressure 999")),
                new DebugGroup("Bring somebody", Names<PassengerType>().Select(type => new DebugButton(text.NameOf(type), "bring " + Key(type))).ToArray()),
                new DebugGroup("Bring somebody with", Names<TellKind>().Select(fault => new DebugButton(text.NameOf(fault), "bring " + Key(fault))).ToArray())),
            new DebugTab(
                "Board",
                Group("Duty", ("Win it", "win"), ("Miss it", "miss")),
                new DebugGroup("Evidence", Names<Suit>().Where(suit => suit != Suit.Soot).SelectMany(suit => new[] { 3, 9 }.Select(
                    value => new DebugButton(text.NameOf(new Flap(suit, value)), "evidence " + Key(suit) + " " + Text(value)))).ToArray()),
                new DebugGroup("Give a seal", rules.Seals.Select(seal => new DebugButton(seal.Name, "seal " + DebugConsole.ShortId(seal.Id))).ToArray()),
                Group("Rack", ("Empty the rack", "unseal all"))),
        };

        /// <summary>As the console writes it: PaperFault becomes paper-fault.</summary>
        internal static string Key(Enum value) =>
            string.Concat(value.ToString().Select((letter, i) => i > 0 && char.IsUpper(letter) ? "-" + char.ToLowerInvariant(letter) : char.ToLowerInvariant(letter).ToString()));

        internal static IEnumerable<T> Names<T>()
            where T : struct, Enum => (T[])Enum.GetValues(typeof(T));

        private static DebugGroup Group(string title, params (string Label, string Line)[] buttons) =>
            new DebugGroup(title, buttons.Select(button => new DebugButton(button.Label, button.Line)).ToArray());

        private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
