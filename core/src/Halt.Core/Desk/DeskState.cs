#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Rules;
using Halt.Core.Serialization;

namespace Halt.Core.Desk
{
    /// <summary>
    /// The train at the platform and everyone on it. This holds the truth about each passenger, so
    /// it stays internal. Views and bots read <see cref="DeskView"/>.
    /// </summary>
    internal sealed class DeskState
    {
        /// <summary>Raise this whenever <see cref="Write"/> changes, even when the size stays the same.</summary>
        public const ushort LayoutVersion = 5;

        private readonly Dictionary<int, IReadOnlyList<Tell>> _tells = new Dictionary<int, IReadOnlyList<Tell>>();
        private readonly Dictionary<int, ClosedCaseView> _closedCases = new Dictionary<int, ClosedCaseView>();
        private BagOnDesk? _bag;

        /// <summary>The next person gets this id. It never goes back, so an id is unique in the run.</summary>
        public int NextPersonId { get; set; } = 1;

        /// <summary>
        /// People another part of the game wants on a coming train, first come first served. They
        /// take seats of the normal passengers.
        /// </summary>
        public List<PassengerType> Expected { get; } = new List<PassengerType>();

        /// <summary>Today's tools and rulebook.</summary>
        public DeskContext Context { get; set; } = DeskContext.Empty;

        /// <summary>Everyone on today's train, in the order they step up.</summary>
        public List<PersonRecord> Train { get; } = new List<PersonRecord>();

        public int PassengersCalled { get; set; }

        public int Pressure { get; set; }

        /// <summary>About the passenger at the desk. Null when nobody stands there.</summary>
        public Knowledge? Knowledge { get; set; }

        /// <summary>How today's cases ended, in the order they closed.</summary>
        public List<CaseResult> Results { get; } = new List<CaseResult>();

        /// <summary>The passenger at the desk. Only ask when <see cref="Knowledge"/> is there.</summary>
        public PersonRecord Current => Train[PassengersCalled - 1];

        /// <summary>The voxels of the bag on the desk, built when first needed.</summary>
        public BagOnDesk Bag(GameRules rules)
        {
            if (_bag == null || _bag.PersonId != Current.Id)
            {
                _bag = new BagOnDesk(Current.Id, Current.Bag, rules);
            }

            return _bag;
        }

        /// <summary>
        /// Everything that is wrong with someone on the train, as the detectors see it. Looked for once
        /// and never saved, because it follows from the record and the rulebook.
        /// </summary>
        public IReadOnlyList<Tell> TellsOf(PersonRecord person, GameRules rules)
        {
            if (!_tells.TryGetValue(person.Id, out IReadOnlyList<Tell>? tells))
            {
                tells = Detectors.FindTells(Inspection.Of(person, new BagContents(person.Bag, rules), Context.Rulebook, rules));
                _tells.Add(person.Id, tells);
            }

            return tells;
        }

        /// <summary>
        /// The truth about everyone whose case is closed. This is the one place that decides who that is:
        /// leave a result out here, and no screen can show what it hides. Kept, so that a bag is built
        /// once, but never saved.
        /// </summary>
        public IReadOnlyList<ClosedCaseView> ClosedCases(GameRules rules)
        {
            var cases = new List<ClosedCaseView>();
            foreach (CaseResult result in Results)
            {
                if (!_closedCases.TryGetValue(result.PersonId, out ClosedCaseView? view))
                {
                    view = new ClosedCaseView(Train.Find(p => p.Id == result.PersonId)!, result, rules);
                    _closedCases.Add(result.PersonId, view);
                }

                cases.Add(view);
            }

            return cases;
        }

        /// <summary>The conductor's tally of today's train. Null while no train stands at the platform.</summary>
        /// <param name="missesTheLast">See <see cref="ConductorsCount.MissesTheLast"/>.</param>
        public TallyView? Tally(GameRules rules, bool missesTheLast)
        {
            if (Train.Count == 0)
            {
                return null;
            }

            PersonRecord? uncounted = missesTheLast ? Train[Train.Count - 1] : null;
            var closed = new List<IReadOnlyList<Tell>>();
            var open = new List<IReadOnlyList<Tell>>();
            foreach (PersonRecord person in Train)
            {
                if (person == uncounted)
                {
                    continue;
                }

                CaseResult? result = Results.Find(r => r.PersonId == person.Id);
                if (result != null)
                {
                    closed.Add(result.Tells);
                }
                else
                {
                    open.Add(TellsOf(person, rules));
                }
            }

            return new TallyView(closed, open, Context.Tools, uncounted != null, uncounted != null && !Results.Exists(r => r.PersonId == uncounted.Id));
        }

        /// <summary>Keeps what the fairness check already found out.</summary>
        public void RememberTells(int personId, IReadOnlyList<Tell> tells) => _tells[personId] = tells;

        /// <summary>Forgets yesterday's train. Ids and expected people stay.</summary>
        public void Clear()
        {
            Context = DeskContext.Empty;
            Train.Clear();
            _tells.Clear();
            _closedCases.Clear();
            PassengersCalled = 0;
            Pressure = 0;
            Knowledge = null;
            Results.Clear();
        }

        public void Write(StateWriter writer)
        {
            writer.WriteInt(NextPersonId);
            writer.WriteInt(Expected.Count);
            foreach (PassengerType type in Expected)
            {
                writer.WriteByte((byte)type);
            }

            Context.Write(writer);
            writer.WriteInt(Train.Count);
            foreach (PersonRecord person in Train)
            {
                person.Write(writer);
            }

            writer.WriteInt(PassengersCalled);
            writer.WriteInt(Pressure);
            writer.WriteBool(Knowledge != null);
            Knowledge?.Write(writer);
            writer.WriteInt(Results.Count);
            foreach (CaseResult result in Results)
            {
                result.Write(writer);
            }
        }

        public static DeskState Read(StateReader reader)
        {
            var desk = new DeskState { NextPersonId = reader.ReadInt() };
            int expected = reader.ReadCount(sizeof(byte));
            for (int i = 0; i < expected; i++)
            {
                desk.Expected.Add((PassengerType)reader.ReadByte());
            }

            desk.Context = DeskContext.Read(reader);
            int people = reader.ReadCount(PersonRecord.SmallestStoredSize);
            for (int i = 0; i < people; i++)
            {
                desk.Train.Add(PersonRecord.Read(reader));
            }

            desk.PassengersCalled = reader.ReadInt();
            desk.Pressure = reader.ReadInt();
            desk.Knowledge = reader.ReadBool() ? Knowledge.Read(reader) : null;
            int results = reader.ReadCount(CaseResult.SmallestStoredSize);
            for (int i = 0; i < results; i++)
            {
                desk.Results.Add(CaseResult.Read(reader));
            }

            if (desk.Results.Exists(result => !desk.Train.Exists(person => person.Id == result.PersonId)))
            {
                throw new DataFormatException("A closed case belongs to nobody on the train.");
            }

            if (desk.PassengersCalled < 0 || desk.PassengersCalled > people || desk.Pressure < 0 || results > people ||
                (desk.Knowledge != null && desk.PassengersCalled == 0))
            {
                throw new DataFormatException("The train has impossible numbers.");
            }

            return desk;
        }
    }
}
