#nullable enable
using System;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;
using Halt.Core.Voxels;

namespace Halt.Core
{
    /// <summary>
    /// Plays one fixed run and compares the result with a known answer. The same check runs in
    /// the cloud, on the Mac and on the phone, which is how we know that they agree.
    /// </summary>
    public static class ReplayCheck
    {
        /// <summary>
        /// The state hash after the fixed run under <see cref="Simulation.RulesVersion"/>. When a
        /// change moves it, raise the rules version in the same commit. Never update it alone.
        /// </summary>
        public const ulong ExpectedHash = 0xf26d58adf2d2c6afUL;

        private const ulong Seed = 9;

        public static bool Passes() => Run() == ExpectedHash;

        public static ulong Run()
        {
            // Frozen numbers, so tuning the real content never moves the answer.
            var rules = new GameRules(
                new DeskRules(11, 2, new[] { 4, 5, 5, 6, 6, 6 }),
                new BoardRules(
                    3,
                    2,
                    3,
                    2,
                    3,
                    5,
                    new[] { 800, 3600, 13000, 42000, 95000, 160000 },
                    new[] { 1000, 1400, 2000 },
                    new[]
                    {
                        new PatternValue(10, 1), new PatternValue(30, 3), new PatternValue(60, 6), new PatternValue(10, 1),
                        new PatternValue(15, 2), new PatternValue(30, 2), new PatternValue(40, 4),
                    }),
                new MaterialTable(Array.Empty<VoxelMaterial>()),
                Array.Empty<ModelDefinition>(),
                new[]
                {
                    Seal("seal.a", new ProofPerFlap(Suit.Paper, 4), new WeightPerPattern(null, 1)),
                    Seal("seal.b", new PinnedValueAgain(2), new TimesIfSuitsScore(3, 1250)),
                    Seal("seal.c", new WeightPerPatternInRow(1, 3), new TimesOnPull(3, 2000)),
                    Seal("seal.d", new WeightPerPattern(PatternKind.Slant, 3)),
                },
                contentHash: 1);

            GameSession session = GameSession.Start(Seed, rules);
            session.Execute(new TakeSeal(0));
            session.Execute(new OpenPlatform());
            session.Execute(new CallNextPassenger());
            session.Execute(new CallNextPassenger());

            // Go through a real save halfway, so packing and loading are covered too.
            session = GameSession.Resume(SaveCodec.Decode(SaveCodec.Encode(session.ToSave())), rules);
            session.Execute(new SendTrain());
            for (int pull = 0; pull < 3; pull++)
            {
                session.Execute(new PullLever());
                session.Execute(new SetLock(pull, true));
                session.Execute(new Reflip());
                session.Execute(new ScoreBoard());
            }

            session.Execute(new LeaveBoard());
            session.Execute(new EndDay());
            session.Execute(new TakeSeal(1));
            session.Execute(new OpenPlatform());
            session.Execute(new CallNextPassenger());
            session.Execute(new SendTrain());
            session.Execute(new PullLever());
            session.Execute(new Reflip());
            return session.StateHash();
        }

        private static SealDefinition Seal(string id, params SealEffect[] effects) =>
            new SealDefinition(id, id, id, 1, "common", effects, null, false);
    }
}
