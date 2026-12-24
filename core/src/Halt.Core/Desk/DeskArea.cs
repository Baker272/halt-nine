#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Areas;
using Halt.Core.Commands;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Modifiers;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;

namespace Halt.Core.Desk
{
    /// <summary>The train, its passengers and everything done at the desk.</summary>
    internal sealed class DeskArea : Area
    {
        public override AreaId Id => AreaId.Desk;

        public override void PhaseStarted(Phase phase, RunState state, GameRules rules, List<GameEvent> events)
        {
            if (phase == Phase.Dawn)
            {
                // Yesterday's train is gone.
                state.Desk.Clear();
            }

            if (phase != Phase.Train)
            {
                return;
            }

            // Every case is decided on arrival, so how far the player gets never changes who is on it.
            int day = state.Flow.Day;
            var seeds = new ulong[rules.Desk.PassengersOnDay(day)];
            for (int i = 0; i < seeds.Length; i++)
            {
                seeds[i] = state.Rolls.For(RollPurpose.CaseSeed, day, i).NextULong();
            }

            state.Desk.CaseSeeds = seeds;
            state.Desk.Pressure = (int)Queries.Resolve(
                new Query(QueryKind.TrainPressure), (long)seeds.Length * rules.Desk.PressurePerPassenger, state, rules).Value;
        }

        public override Rejection Check(RunState state, GameRules rules, Command command)
        {
            if (state.Flow.Phase != Phase.Train)
            {
                return Rejection.NotInThisPhase;
            }

            switch (command)
            {
                case CallNextPassenger _:
                    if (state.Desk.PassengersCalled == state.Desk.CaseSeeds.Length)
                    {
                        return Rejection.NoPassengersLeft;
                    }

                    return state.Desk.Pressure < rules.Desk.CallPassengerCost ? Rejection.NotEnoughPressure : Rejection.None;
                case SendTrain _:
                    return Rejection.None;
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
                    desk.Pressure -= rules.Desk.CallPassengerCost;
                    desk.PassengersCalled++;
                    events.Add(new PassengerCalled(desk.PassengersCalled, rules.Desk.CallPassengerCost, desk.Pressure));
                    break;
                case SendTrain _:
                    events.Add(new TrainLeft(desk.CaseSeeds.Length - desk.PassengersCalled));
                    FlowArea.FinishPhase(state, rules, events);
                    break;
            }
        }

        public override void AddLegal(RunState state, GameRules rules, List<Command> legal)
        {
            foreach (Command command in new Command[] { new CallNextPassenger(), new SendTrain() })
            {
                if (Check(state, rules, command) == Rejection.None)
                {
                    legal.Add(command);
                }
            }
        }

        public override Command ReadCommand(ushort number, StateReader reader) => number switch
        {
            CallNextPassenger.StoredNumber => new CallNextPassenger(),
            SendTrain.StoredNumber => new SendTrain(),
            _ => throw new DataFormatException("Unknown command number " + number + "."),
        };
    }
}
