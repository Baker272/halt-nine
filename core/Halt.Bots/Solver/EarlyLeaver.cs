#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core;
using Halt.Core.Desk;

namespace Halt.Bots.Solver
{
    /// <summary>
    /// Plays like the solver it is given, but lets the train go with people still on it. Their calls
    /// are Pressure saved for the Board, so this shows whether that pays.
    /// </summary>
    public sealed class EarlyLeaver : IDeskPlayer
    {
        private readonly CaseSolver _solver;
        private readonly Func<DeskView, bool> _stops;

        /// <param name="solver">Plays everyone who is called.</param>
        /// <param name="stops">Asked before each call.</param>
        public EarlyLeaver(CaseSolver solver, Func<DeskView, bool> stops)
        {
            _solver = solver;
            _stops = stops;
        }

        public IReadOnlyList<SolvedCase> PlayTrain(Simulation run)
        {
            var cases = new List<SolvedCase>();
            for (DeskView desk = run.Observe().Desk; desk.PassengersCalled < desk.PassengersOnTrain && !_stops(desk); desk = run.Observe().Desk)
            {
                cases.Add(_solver.PlayNext(run));
            }

            return cases;
        }
    }
}
