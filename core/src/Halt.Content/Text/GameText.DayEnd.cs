#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;

namespace Halt.Content
{
    // What mattered on a day.
    public sealed partial class GameText
    {
        /// <summary>
        /// What mattered today, for the end of the day beside <see cref="DayEnd"/>. Empty while
        /// <see cref="Observation.DayEnd"/> is null. What a missed Duty does is in <see cref="DayEnd"/>.
        /// </summary>
        public IReadOnlyList<DayMoment> WhatMattered(Observation now)
        {
            if (!(now.DayEnd is { } day))
            {
                return Array.Empty<DayMoment>();
            }

            var moments = new List<DayMoment> { new DayMoment(DayMomentKind.BestPull, AboutBestPull(day.BestPull, now.Board.Results.Count)) };
            if (day.Exhibits.Cases.Count > 0)
            {
                moments.Add(new DayMoment(DayMomentKind.Exhibits, AboutExhibits(day.Exhibits)));
            }

            return moments;
        }

        private IReadOnlyList<TextLine> AboutBestPull(BestPullView? pull, int pulls)
        {
            if (pull == null)
            {
                return new[] { _table.Line("mattered.pull.none") };
            }

            TextLine headline = _table.Line(
                pulls == 1 ? "mattered.pull.only" : "mattered.pull", new Slot("pull", pull.Number), new Slot("score", pull.Result.Sheet.Total.Value));
            if (!(pull.Carrier is { } carrier))
            {
                return new[] { headline, _table.Line(pull.Evidence.Count == 0 ? "mattered.carrier.no_evidence" : "mattered.carrier.nobody") };
            }

            return new[]
            {
                headline,
                AboutCarrier(carrier),
                _table.Line("mattered.carrier.without", new Slot("flap", NameOf(carrier.Flap)), new Slot("score", carrier.ScoreWithout.Value)),
            };
        }

        private TextLine AboutCarrier(PinnedEvidence carrier)
        {
            if (!(carrier.From is { } result))
            {
                return _table.Line("mattered.carrier.unknown");
            }

            var name = new Slot("name", result.Name);
            if (carrier.Tell is { } tell)
            {
                return tell.Kind == TellKind.ForbiddenGoods
                    ? _table.Line("mattered.carrier.goods", Filled("fact", tell.Fact), name)
                    : _table.Line("mattered.carrier.tell", name, new Slot("tell", NameOf(tell.Kind)));
            }

            return _table.Line(result.Tells.Count == 0 ? "mattered.carrier.clean" : "mattered.carrier.unproven", name);
        }

        private IReadOnlyList<TextLine> AboutExhibits(ExhibitsView exhibits)
        {
            var lines = new List<TextLine>();
            if (exhibits.Used > 0)
            {
                string key = exhibits.Added > 0 ? "mattered.exhibit" : "mattered.exhibit.nothing";
                lines.Add(_table.Line(_table.FormFor(key, exhibits.Used), new Slot("number", exhibits.Used), new Slot("score", exhibits.Added)));
            }

            if (exhibits.Unused > 0)
            {
                lines.Add(_table.Line(_table.FormFor("mattered.exhibit.unused", exhibits.Unused), new Slot("number", exhibits.Unused)));
            }

            return lines;
        }
    }
}
