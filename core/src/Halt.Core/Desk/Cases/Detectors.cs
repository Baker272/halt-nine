#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk.Facts;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Looks for one kind of trouble. It judges by the rulebook, never by numbers of its own.</summary>
    internal abstract class Detector
    {
        private readonly TellKind _kind;
        private readonly Suit _suit;

        protected Detector(TellKind kind, Suit suit)
        {
            _kind = kind;
            _suit = suit;
        }

        public abstract void Look(Inspection at, List<Tell> found);

        /// <param name="stamp">The rulebook line that says which stamp this calls for.</param>
        /// <param name="against">The facts that prove it. Any one will do. Nulls are left out.</param>
        protected Tell Report(Inspection at, FactField stamp, Fact fact, params Fact?[] against) =>
            Make(at, stamp, fact, isEnoughAlone: false, against);

        /// <summary>For a fact that proves the point without a second one.</summary>
        protected Tell ReportAlone(Inspection at, FactField stamp, Fact fact, params Fact?[] against) =>
            Make(at, stamp, fact, isEnoughAlone: true, against);

        /// <summary>The number in a rulebook line, or 0 when there is no such line.</summary>
        protected static int NumberOf(Fact? line) => line?.Value.Number ?? 0;

        private Tell Make(Inspection at, FactField stamp, Fact fact, bool isEnoughAlone, Fact?[] against)
        {
            Fact line = at.Line(stamp) ?? throw new InvalidOperationException("The rulebook does not say which stamp " + _kind + " calls for.");
            var clashes = new List<Fact>();
            foreach (Fact? other in against)
            {
                if (other != null)
                {
                    clashes.Add(other);
                }
            }

            return new Tell(_kind, _suit, line, fact, clashes, isEnoughAlone);
        }
    }

    internal static class Detectors
    {
        private static readonly Detector[] All =
        {
            new ExpiredPaper(), new IssuedOnClosedDay(), new WrongSealShape(), new WrongPhoto(FactField.Scar), new WrongPhoto(FactField.Height),
            new BadSerial(), new NotOnThisLine(), new NameSpelledTwoWays(), new MissingDocument(),
            new PapersDisagree(FactField.Destination), new PapersDisagree(FactField.StayDays),
            new WeightMismatch(), new LeanMismatch(FactField.SideLean), new LeanMismatch(FactField.DepthLean), new SomethingHidden(), new ForbiddenGoods(),
            new StoryMismatch(TellKind.WrongStay, FactField.StayDays), new StoryMismatch(TellKind.WrongOrigin, FactField.BoardedAt),
            new StoryMismatch(TellKind.WrongPurpose, FactField.Purpose), new StoryMismatch(TellKind.WrongDestination, FactField.Destination),
            new WrongLandmark(),
        };

        /// <summary>Everything wrong with these facts, papers first, then goods, then words.</summary>
        public static IReadOnlyList<Tell> FindTells(Inspection at)
        {
            var found = new List<Tell>();
            foreach (Detector detector in All)
            {
                detector.Look(at, found);
            }

            return found;
        }
    }
}
