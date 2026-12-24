#nullable enable
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Events;
using Xunit;

namespace Halt.Tests
{
    public class CallNextPassengerTests
    {
        [Fact]
        public void The_first_train_has_four_passengers_and_44_pressure()
        {
            Simulation run = Simulation.StartRun(9, TestRules.Default());
            Assert.Equal(1, run.State.Day);
            Assert.Equal(4, run.State.Train.CaseSeeds.Count);
            Assert.Equal(44, run.State.Train.Pressure);
        }

        [Fact]
        public void Calling_spends_pressure_and_reports_the_passenger()
        {
            Simulation run = Simulation.StartRun(9, TestRules.Default());
            CommandResult result = run.Execute(new CallNextPassenger());

            Assert.True(result.Accepted);
            var called = Assert.IsType<PassengerCalled>(Assert.Single(result.Events));
            Assert.Equal(1, called.Number);
            Assert.Equal(run.State.Train.CaseSeeds[0], called.CaseSeed);
            Assert.Equal(2, called.PressureSpent);
            Assert.Equal(42, called.PressureLeft);
            Assert.Equal(42, run.State.Train.Pressure);
        }

        [Fact]
        public void An_empty_train_refuses_and_changes_nothing()
        {
            Simulation run = Simulation.StartRun(9, TestRules.Default());
            for (int i = 0; i < 4; i++)
            {
                Assert.True(run.Execute(new CallNextPassenger()).Accepted);
            }

            AssertRefused(run, Rejection.NoPassengersLeft);
        }

        [Fact]
        public void Too_little_pressure_refuses_and_changes_nothing()
        {
            // 4 passengers x 1 Pressure pays for one call at 3.
            Simulation run = Simulation.StartRun(9, TestRules.With(1, 3, 1));
            Assert.True(run.Execute(new CallNextPassenger()).Accepted);
            AssertRefused(run, Rejection.NotEnoughPressure);
        }

        private static void AssertRefused(Simulation run, Rejection reason)
        {
            ulong before = run.StateHash();
            CommandResult result = run.Execute(new CallNextPassenger());
            Assert.Equal(reason, result.Rejection);
            Assert.Empty(result.Events);
            Assert.Equal(before, run.StateHash());
        }
    }
}
