#if HALT_DEBUG || UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Rules;
using Halt.Core.State;

namespace Halt.Core.Debugging
{
    public enum PassengerPlace
    {
        OnTheTrain,
        AtTheDesk,
        Closed,
    }

    /// <summary>
    /// How somebody on today's train really is, also before their case is closed. It is not a part of
    /// the <see cref="Observation"/>, so no screen of the game and no bot can come across it.
    /// </summary>
    public sealed class PassengerTruth
    {
        private PassengerTruth(PassengerPlace place, CaseResult @case)
        {
            Place = place;
            Case = @case;
        }

        public PassengerPlace Place { get; }

        /// <summary>The case as if the train had left now, without the pay. The texts for closed cases fit it.</summary>
        public CaseResult Case { get; }

        internal static IReadOnlyList<PassengerTruth> OfTrain(RunState state, GameRules rules)
        {
            DeskState desk = state.Desk;
            var all = new List<PassengerTruth>();
            foreach (PersonRecord person in desk.Train)
            {
                IReadOnlyList<Tell> tells = desk.TellsOf(person, rules);
                PassengerPlace place = desk.Results.Exists(result => result.PersonId == person.Id) ? PassengerPlace.Closed
                    : desk.Knowledge != null && desk.Current.Id == person.Id ? PassengerPlace.AtTheDesk : PassengerPlace.OnTheTrain;
                all.Add(new PassengerTruth(place, new CaseResult(
                    person.Id, person.Name, person.Type, null, Judge.RightVerdict(tells, desk.Context.Rulebook), tells.Count == 0, false,
                    Array.Empty<Flap>(), tells, person.Documents.Select(paper => paper.Kind).ToArray())));
            }

            return all;
        }
    }
}
#endif
