#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.World;

namespace Halt.Content
{
    // What passengers say. No line has quotation marks.
    public sealed partial class GameText
    {
        private const int GreetingTopic = 0;
        private const int ReplyTopic = 1;
        private const int StampTopic = 2;

        /// <summary>
        /// The first thing somebody says at the desk. It says nothing about the case. A few people a day
        /// talk about their train instead of only saying hello.
        /// </summary>
        public TextLine Greeting(Observation now, int personId) =>
            now.Theme is { } theme && now.Desk.Passenger is { MentionsTheme: true } person && person.PersonId == personId
                ? AboutTheTrain(theme, personId, now.Voice)
                : Spoken(now, personId, "greeting", GreetingTopic);

        /// <summary>
        /// One line for each fact in <see cref="Halt.Core.Desk.PassengerView.Statement"/>, in the same order.
        /// </summary>
        public IReadOnlyList<TextLine> Statement(Observation now, int personId, IReadOnlyList<Fact> statement) =>
            statement.Select(said => Says(now, personId, said)).ToArray();

        /// <summary>
        /// How somebody takes a question. The whole line is the answer's fact. Each further question gets
        /// the next version, so nobody says the same thing twice in a row.
        /// </summary>
        public TextLine Reply(Observation now, int personId, Fact answer)
        {
            TextLine line = Spoken(now, personId, TextTable.KeyOf((Reply)answer.Value.Number), ReplyTopic, answer.Ref.Index);
            return new TextLine(new[] { new TextPart(line.ToString(), answer) });
        }

        /// <summary>What somebody says to their stamp. It depends on the stamp and never on whether it was right.</summary>
        public TextLine Reaction(Observation now, int personId, Verdict stamp) => Spoken(now, personId, TextTable.KeyOf(stamp), StampTopic);

        internal TextLine AboutTheTrain(Term theme, int personId, int run)
        {
            Voice voice = Voice.Of(personId, run);
            return _table.Line("say." + voice.Manner + "." + theme.Id + "." + voice.ThemeVersion);
        }

        private TextLine Says(Observation now, int personId, Fact said) =>
            Spoken(now, personId, TextTable.KeyOf(said.Ref.Field), (int)said.Ref.Field, 0, Filled(SlotFor(said.Ref.Field), said));

        private static string SlotFor(FactField field) => field switch
        {
            FactField.Destination => "place",
            FactField.BoardedAt => "place",
            FactField.Landmark => "landmark",
            FactField.StayDays => "days",
            FactField.Purpose => "purpose",
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Nobody talks about this."),
        };

        private TextLine Spoken(Observation now, int personId, string about, int topic, int turn = 0, params Slot[] slots)
        {
            Voice voice = Voice.Of(personId, now.Voice);
            return _table.Line("say." + voice.Manner + "." + about + "." + voice.VersionFor(topic, turn), slots);
        }
    }
}
