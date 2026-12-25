#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Areas;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Modifiers;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;
using Halt.Core.Voxels;

namespace Halt.Core.Desk
{
    /// <summary>The train, its passengers and everything done at the desk.</summary>
    internal sealed class DeskArea : Area
    {
        internal static readonly Verdict[] Verdicts = { Verdict.Pass, Verdict.Refuse, Verdict.Detain, Verdict.Settle, Verdict.Seal };

        public override AreaId Id => AreaId.Desk;

        public override void PhaseStarted(Phase phase, RunState state, GameRules rules, List<GameEvent> events)
        {
            DeskState desk = state.Desk;
            switch (phase)
            {
                case Phase.Dawn:
                    // Yesterday's train is gone, and today's rulebook is on the desk.
                    desk.Clear();
                    desk.Context = new DeskContext(DeskTools.All, RulebookWriter.Write(state.Flow.Day, state.Rolls, rules, FirstDay.IsToday(state)));
                    break;
                case Phase.Train:
                    Arrival.Fill(state, rules, CostsNow(state, rules));
                    desk.Pressure = (int)Queries.Resolve(
                        new Query(QueryKind.TrainPressure), (long)desk.Train.Count * rules.Desk.PressurePerPassenger, state, rules).Value;
                    events.Add(new TrainArrived(desk.Tally(rules, ConductorsCount.MissesTheLast(state))!));
                    break;
            }
        }

        public override void CheckLoaded(RunState state, GameRules rules)
        {
            foreach (PersonRecord person in state.Desk.Train)
            {
                if (!rules.HasBag(person.Bag.ModelId))
                {
                    throw new DataFormatException("The bag " + person.Bag.ModelId + " no longer exists.");
                }

                if (!rules.World.People.HasBody(person.BodyId))
                {
                    throw new DataFormatException("The body " + person.BodyId + " no longer exists.");
                }

                foreach (FoldedCloth piece in person.Bag.Clothes)
                {
                    if (!piece.FitsInto(rules.EmptyBag(person.Bag.ModelId), rules))
                    {
                        throw new DataFormatException("The clothes in " + person.Bag.ModelId + " no longer fit.");
                    }
                }

                foreach (PackedItem item in person.Bag.Items)
                {
                    if (!rules.World.HasGoods(item.GoodsId))
                    {
                        throw new DataFormatException("The goods " + item.GoodsId + " no longer exist.");
                    }
                }
            }
        }

        public static DeskCosts CostsNow(RunState state, GameRules rules) => new DeskCosts(
            CostOf(DeskTool.Call, state, rules),
            CostOf(DeskTool.Scale, state, rules),
            CostOf(DeskTool.Bag, state, rules),
            CostOf(DeskTool.XRay, state, rules),
            CostOf(DeskTool.PryBar, state, rules),
            CostOf(DeskTool.Question, state, rules));

        /// <summary>What an action costs right now.</summary>
        private static int CostOf(string tool, RunState state, GameRules rules)
        {
            DeskCosts costs = rules.Desk.Costs;
            int start = tool switch
            {
                DeskTool.Call => costs.Call,
                DeskTool.Scale => costs.Weigh,
                DeskTool.Bag => costs.OpenBag,
                DeskTool.XRay => costs.XRay,
                DeskTool.PryBar => costs.Cut,
                DeskTool.Question => costs.Ask,
                _ => throw new ArgumentException("Unknown tool " + tool + ".", nameof(tool)),
            };
            return (int)Queries.Resolve(new Query(QueryKind.DeskCost, tool), start, state, rules).Value;
        }

        public override Rejection Check(RunState state, GameRules rules, Command command)
        {
            if (state.Flow.Phase != Phase.Train)
            {
                return Rejection.NotInThisPhase;
            }

            switch (command)
            {
                case SendTrain _:
                    return Rejection.None;
                case CallNextPassenger _:
                    return CheckCall(state, rules);
            }

            Knowledge? knowledge = state.Desk.Knowledge;
            if (knowledge == null)
            {
                return Rejection.NobodyAtTheDesk;
            }

            switch (command)
            {
                case Weigh _:
                    return CheckTool(state, rules, DeskTools.Scale, DeskTool.Scale, FactList.Find(knowledge.Facts, CaseFacts.ScaleWeight) == null);
                case OpenBag _:
                    return CheckTool(state, rules, DeskTools.Bag, DeskTool.Bag, !knowledge.IsBagOpen);
                case TakeXRay _:
                    return CheckTool(state, rules, DeskTools.XRay, DeskTool.XRay, knowledge.PlateAfterCuts != knowledge.Cuts.Count);
                case Cut cut:
                    Rejection rejection = CheckTool(state, rules, DeskTools.PryBar, DeskTool.PryBar, isNew: true);
                    return rejection != Rejection.None ? rejection : FindCut(state, rules, cut).IsEmpty ? Rejection.NothingToCut : Rejection.None;
                case Ask ask:
                    return CheckAsk(state, rules, knowledge, ask);
                case Cite cite:
                    return CheckCite(state, knowledge, cite);
                case Withdraw withdraw:
                    return withdraw.Index >= 0 && withdraw.Index < knowledge.Citations.Count ? Rejection.None : Rejection.NoSuchCitation;
                case Stamp stamp:
                    return rules.Desk.IsInUse(stamp.Verdict) ? Rejection.None : Rejection.StampNotInUse;
                default:
                    throw new ArgumentException("This area does not know the command.", nameof(command));
            }
        }

        public override void Apply(RunState state, GameRules rules, Command command, List<GameEvent> events)
        {
            DeskState desk = state.Desk;
            switch (command)
            {
                case CallNextPassenger _:
                    int callCost = Spend(state, rules, DeskTool.Call);
                    desk.PassengersCalled++;
                    desk.Knowledge = new Knowledge();
                    events.Add(new PassengerCalled(desk.PassengersCalled, WasCounted(state), callCost, desk.Pressure));
                    return;
                case SendTrain _:
                    LetTrainLeave(state, rules, events);
                    return;
            }

            Knowledge knowledge = desk.Knowledge!;
            BagOnDesk bag = desk.Bag(rules);
            switch (command)
            {
                case Weigh _:
                    List<Fact> shown = CaseFacts.OnTheScale(bag.Contents);
                    shown.ForEach(knowledge.Reveal);
                    events.Add(new BagWeighed(shown, RevealExpectedLean(knowledge, bag), Spend(state, rules, DeskTool.Scale), desk.Pressure));
                    break;
                case OpenBag _:
                    knowledge.IsBagOpen = true;
                    IReadOnlyList<Fact> inside = RevealGoods(knowledge, bag, removed: null);
                    events.Add(new BagOpened(inside, RevealExpectedLean(knowledge, bag), Spend(state, rules, DeskTool.Bag), desk.Pressure));
                    break;
                case TakeXRay _:
                    knowledge.PlateAfterCuts = knowledge.Cuts.Count;
                    List<Fact> shadows = CaseFacts.Shadows(bag.Interior, bag.Closed(knowledge.Cuts, knowledge.Cuts.Count), rules.Materials);
                    shadows.ForEach(knowledge.Reveal);
                    events.Add(new XRayTaken(shadows, Spend(state, rules, DeskTool.XRay), desk.Pressure));
                    break;
                case Cut cut:
                    var made = new BagCut(cut.Face, cut.U, cut.V, FindCut(state, rules, cut));
                    knowledge.Cuts.Add(made);
                    IReadOnlyList<Fact> behind = RevealGoods(knowledge, bag, made.Removed);
                    events.Add(new BagWasCut(made, bag, knowledge, behind, Spend(state, rules, DeskTool.PryBar), desk.Pressure));
                    break;
                case Ask ask:
                    knowledge.Questions.Add(new Citation(ask.First, ask.Second));
                    Fact answer = CaseFacts.Answer(knowledge.Questions.Count - 1, ReplyTo(ask, state, rules));
                    knowledge.Reveal(answer);
                    events.Add(new QuestionAnswered(ask.First, ask.Second, answer, Spend(state, rules, DeskTool.Question), desk.Pressure));
                    break;
                case Cite cite:
                    knowledge.Citations.Add(new Citation(cite.First, cite.Second));
                    events.Add(new CitationsChanged(knowledge.Citations.ToArray()));
                    break;
                case Withdraw withdraw:
                    knowledge.Citations.RemoveAt(withdraw.Index);
                    events.Add(new CitationsChanged(knowledge.Citations.ToArray()));
                    break;
                case Stamp stamp:
                    CaseResult result = CloseCase(state, rules, desk.Current, stamp.Verdict, knowledge.Citations);
                    desk.Knowledge = null;
                    events.Add(new PassengerStamped(result));
                    break;
            }
        }

        public override void AddLegal(RunState state, GameRules rules, List<Command> legal)
        {
            AddIfLegal(new CallNextPassenger());
            AddIfLegal(new SendTrain());
            Knowledge? knowledge = state.Flow.Phase == Phase.Train ? state.Desk.Knowledge : null;
            if (knowledge == null)
            {
                return;
            }

            AddIfLegal(new Weigh());
            AddIfLegal(new OpenBag());
            AddIfLegal(new TakeXRay());
            VoxelVolume bag = state.Desk.Bag(rules).Contents.Whole;
            for (var face = FaceDirection.Right; face <= FaceDirection.Toward; face++)
            {
                var frame = new FaceFrame(bag, face);
                AddIfLegal(new Cut(face, frame.SizeU / 2, frame.SizeV / 2));
            }

            AddSampleComparisons();
            for (int i = 0; i < knowledge.Citations.Count; i++)
            {
                AddIfLegal(new Withdraw(i));
            }

            foreach (Verdict verdict in Verdicts)
            {
                AddIfLegal(new Stamp(verdict));
            }

            // There are hundreds of pairs, so this offers the first legal one for each kind of fact.
            void AddSampleComparisons()
            {
                List<Fact> known = CaseFacts.Known(state.Desk.Current, knowledge);
                var all = new List<Fact>(known);
                all.AddRange(state.Desk.Context.Rulebook);
                var asked = new HashSet<FactKind>();
                foreach (Fact first in known)
                {
                    foreach (Fact second in all)
                    {
                        if (!asked.Contains(first.Value.Kind) && CaseFacts.AreComparable(first, second) &&
                            AddIfLegal(new Ask(first.Ref, second.Ref)))
                        {
                            asked.Add(first.Value.Kind);
                            AddIfLegal(new Cite(first.Ref, second.Ref));
                        }
                    }
                }

                AddIfLegal(new Cite(known[known.Count - 1].Ref));
                AddIfLegal(new Cite(known[0].Ref));
            }

            bool AddIfLegal(Command command)
            {
                bool isLegal = Check(state, rules, command) == Rejection.None;
                if (isLegal)
                {
                    legal.Add(command);
                }

                return isLegal;
            }
        }

        public override Command ReadCommand(ushort number, StateReader reader) => number switch
        {
            CallNextPassenger.StoredNumber => new CallNextPassenger(),
            SendTrain.StoredNumber => new SendTrain(),
            Weigh.StoredNumber => new Weigh(),
            OpenBag.StoredNumber => new OpenBag(),
            TakeXRay.StoredNumber => new TakeXRay(),
            Cut.StoredNumber => Cut.Read(reader),
            Ask.StoredNumber => Ask.Read(reader),
            Cite.StoredNumber => Cite.Read(reader),
            Withdraw.StoredNumber => Withdraw.Read(reader),
            Stamp.StoredNumber => Stamp.Read(reader),
            _ => throw new DataFormatException("Unknown command number " + number + "."),
        };

        /// <summary>Whether the passenger at the desk is in the conductor's tally.</summary>
        internal static bool WasCounted(RunState state) =>
            !ConductorsCount.MissesTheLast(state) || state.Desk.PassengersCalled < state.Desk.Train.Count;

        private static Rejection CheckCall(RunState state, GameRules rules)
        {
            if (state.Desk.Knowledge != null)
            {
                return Rejection.SomeoneIsWaiting;
            }

            return state.Desk.PassengersCalled == state.Desk.Train.Count
                ? Rejection.NoPassengersLeft
                : CheckPressure(state, rules, DeskTool.Call);
        }

        private static Rejection CheckTool(RunState state, GameRules rules, DeskTools tool, string costId, bool isNew)
        {
            if ((state.Desk.Context.Tools & tool) == 0)
            {
                return Rejection.ToolNotOwned;
            }

            return isNew ? CheckPressure(state, rules, costId) : Rejection.NothingNew;
        }

        private static Rejection CheckPressure(RunState state, GameRules rules, string costId) =>
            state.Desk.Pressure < CostOf(costId, state, rules) ? Rejection.NotEnoughPressure : Rejection.None;

        private static Rejection CheckAsk(RunState state, GameRules rules, Knowledge knowledge, Ask ask)
        {
            Fact? first = FindKnown(state, ask.First);
            Fact? second = FindKnown(state, ask.Second);
            if (first == null || second == null)
            {
                return Rejection.UnknownFact;
            }

            if (!CaseFacts.AreComparable(first, second))
            {
                return Rejection.NotComparable;
            }

            return knowledge.Questions.Exists(q => q.IsSameAs(ask.First, ask.Second))
                ? Rejection.NothingNew
                : CheckPressure(state, rules, DeskTool.Question);
        }

        private static Rejection CheckCite(RunState state, Knowledge knowledge, Cite cite)
        {
            if (FindKnown(state, cite.First) == null || (cite.Second != null && FindKnown(state, cite.Second.Value) == null))
            {
                return Rejection.UnknownFact;
            }

            if (cite.Second != null && cite.Second.Value.Equals(cite.First))
            {
                return Rejection.NotComparable;
            }

            if (knowledge.Citations.Exists(c => c.IsSameAs(cite.First, cite.Second)))
            {
                return Rejection.NothingNew;
            }

            return knowledge.Citations.Count == Cite.MostForOneCase ? Rejection.TooManyCitations : Rejection.None;
        }

        /// <summary>A fact from the rulebook or about the passenger at the desk. Null while the player has not found it.</summary>
        private static Fact? FindKnown(RunState state, FactRef reference) => reference.Source == FactSource.Rulebook
            ? FactList.Find(state.Desk.Context.Rulebook, reference)
            : FactList.Find(CaseFacts.Known(state.Desk.Current, state.Desk.Knowledge!), reference);

        /// <summary>The box a cut would take out. Empty when the place is not on that side or nothing is there.</summary>
        private static VoxelBox FindCut(RunState state, GameRules rules, Cut cut)
        {
            List<BagCut> earlier = state.Desk.Knowledge!.Cuts;
            VoxelVolume bag = state.Desk.Bag(rules).Closed(earlier, earlier.Count);
            if (cut.Face > FaceDirection.Toward || !new FaceFrame(bag, cut.Face).Contains(cut.U, cut.V))
            {
                return default;
            }

            return Cutter.Find(bag, rules.Materials, cut.Face, cut.U, cut.V);
        }

        /// <summary>Adds everything that can be seen in the bag now and could not be seen before.</summary>
        private static IReadOnlyList<Fact> RevealGoods(Knowledge knowledge, BagOnDesk bag, VoxelBox? removed)
        {
            // Without a hole nothing shows but what lies in the open rooms, so there is no need to look closer.
            bool hasHoles = knowledge.Cuts.Count > 0;
            Exposure? closed = hasHoles ? bag.ExposureOf(open: false, knowledge.Cuts) : null;
            Exposure? open = hasHoles && knowledge.IsBagOpen ? bag.ExposureOf(open: true, knowledge.Cuts) : null;
            var found = new List<Fact>();
            for (int i = 0; i < bag.Contents.Record.Items.Count; i++)
            {
                Fact goods = CaseFacts.Goods(bag.Contents.Record.Items[i]);
                bool isSeen = (knowledge.IsBagOpen && bag.Contents.LiesOpen(i)) ||
                    (closed != null && bag.Contents.CanRecognise(i, closed)) ||
                    (open != null && bag.Contents.CanRecognise(i, open)) ||
                    (removed != null && bag.Contents.IsTouchedBy(i, removed.Value, bag.Closed(knowledge.Cuts, knowledge.Cuts.Count - 1)));
                if (isSeen && FactList.Find(knowledge.Facts, goods.Ref) == null)
                {
                    found.Add(goods);
                }
            }

            // Sorted by place, because the order of packing would tell which things were added last.
            found.Sort((a, b) => a.Ref.Index.CompareTo(b.Ref.Index));
            found.ForEach(knowledge.Reveal);
            return found;
        }

        /// <summary>
        /// The player knows the bag from the catalogue and sees what lies in it, so they can guess how it
        /// should stand on the scale. Empty until the bag was both weighed and opened.
        /// </summary>
        private static IReadOnlyList<Fact> RevealExpectedLean(Knowledge knowledge, BagOnDesk bag)
        {
            if (!knowledge.IsBagOpen || FactList.Find(knowledge.Facts, CaseFacts.ScaleWeight) == null)
            {
                return Array.Empty<Fact>();
            }

            List<Fact> expected = CaseFacts.ExpectedOnTheScale(bag.Contents);
            expected.ForEach(knowledge.Reveal);
            return expected;
        }

        private static Reply ReplyTo(Ask ask, RunState state, GameRules rules)
        {
            foreach (Tell tell in state.Desk.TellsOf(state.Desk.Current, rules))
            {
                if (tell.IsProvenBy(ask.First, ask.Second))
                {
                    return Reply.NoAnswer;
                }
            }

            FactValue first = FindKnown(state, ask.First)!.Value;
            return first.Equals(FindKnown(state, ask.Second)!.Value) ? Reply.NothingToExplain : Reply.GoodReason;
        }

        private static void LetTrainLeave(RunState state, GameRules rules, List<GameEvent> events)
        {
            DeskState desk = state.Desk;
            int next = desk.Knowledge == null ? desk.PassengersCalled : desk.PassengersCalled - 1;
            desk.Knowledge = null;
            var unprocessed = new List<CaseResult>();
            for (int i = next; i < desk.Train.Count; i++)
            {
                unprocessed.Add(CloseCase(state, rules, desk.Train[i], verdict: null, Array.Empty<Citation>()));
            }

            events.Add(new TrainLeft(unprocessed));
            FlowArea.FinishPhase(state, rules, events);
        }

        /// <summary>Judges one case and pays for it. Also for debug commands, which must pay like the desk.</summary>
        internal static CaseResult CloseCase(
            RunState state, GameRules rules, PersonRecord person, Verdict? verdict, IReadOnlyList<Citation> citations)
        {
            int day = state.Flow.Day;
            CaseResult result = Judge.Close(
                person, verdict, state.Desk.TellsOf(person, rules), state.Desk.Context.Rulebook, citations, rules.Desk, day, state.Rolls.For(RollPurpose.VerdictFlaps, day, person.Id));
            foreach (Flap flap in result.Flaps)
            {
                (flap.Suit == Suit.Soot ? state.Flaps.Pool : state.Flaps.Evidence).Add(flap);
            }

            state.Desk.Results.Add(result);
            return result;
        }

        private static int Spend(RunState state, GameRules rules, string tool)
        {
            int cost = CostOf(tool, state, rules);
            state.Desk.Pressure -= cost;
            return cost;
        }
    }
}
