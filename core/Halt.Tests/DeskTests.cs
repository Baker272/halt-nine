#nullable enable
using System.Linq;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Xunit;

namespace Halt.Tests
{
    public class DeskTests
    {
        [Fact]
        public void The_first_train_has_four_passengers_and_44_pressure()
        {
            Observation now = TestRules.AtTheDesk().Observe();
            Assert.Equal(1, now.Day);
            Assert.Equal(Phase.Train, now.Phase);
            Assert.Equal(4, now.Desk.PassengersOnTrain);
            Assert.Equal(44, now.Desk.Pressure);
        }

        [Fact]
        public void Calling_spends_pressure_and_reports_the_passenger()
        {
            Simulation run = TestRules.AtTheDesk();
            CommandResult result = run.Execute(new CallNextPassenger());

            Assert.True(result.Accepted);
            var called = Assert.IsType<PassengerCalled>(Assert.Single(result.Events));
            Assert.Equal(1, called.Number);
            Assert.Equal(2, called.PressureSpent);
            Assert.Equal(42, called.PressureLeft);
            Assert.Equal(42, run.Observe().Desk.Pressure);
        }

        [Fact]
        public void An_empty_train_refuses_and_changes_nothing()
        {
            Simulation run = TestRules.AtTheDesk();
            for (int i = 0; i < 4; i++)
            {
                Assert.True(run.Execute(new CallNextPassenger()).Accepted);
            }

            AssertRefused(run, new CallNextPassenger(), Rejection.NoPassengersLeft);
        }

        [Fact]
        public void Too_little_pressure_refuses_and_changes_nothing()
        {
            // 4 passengers x 1 Pressure pays for one call at 3.
            Simulation run = TestRules.AtTheDesk(9, TestRules.With(1, 3, 1));
            Assert.True(run.Execute(new CallNextPassenger()).Accepted);
            AssertRefused(run, new CallNextPassenger(), Rejection.NotEnoughPressure);
        }

        [Fact]
        public void Nobody_can_be_called_before_the_platform_opens() =>
            AssertRefused(Simulation.StartRun(9, TestRules.Default()), new CallNextPassenger(), Rejection.NotInThisPhase);

        [Fact]
        public void Sending_the_train_counts_who_was_not_checked()
        {
            Simulation run = TestRules.AtTheDesk();
            run.Execute(new CallNextPassenger());
            CommandResult result = run.Execute(new SendTrain());
            Assert.Equal(3, result.Events.OfType<TrainLeft>().Single().Unprocessed);
            Assert.NotEqual(Phase.Train, run.Observe().Phase);
        }

        private static void AssertRefused(Simulation run, Command command, Rejection reason)
        {
            ulong before = run.StateHash();
            CommandResult result = run.Execute(command);
            Assert.Equal(reason, result.Rejection);
            Assert.Empty(result.Events);
            Assert.Equal(before, run.StateHash());
        }
    }
}
