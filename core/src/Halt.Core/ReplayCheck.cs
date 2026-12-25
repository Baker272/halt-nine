#nullable enable
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;
using Halt.Core.Voxels;

namespace Halt.Core
{
    /// <summary>
    /// Plays one fixed run, with the cast of a first day and an ordinary day after it, and compares the result with a known answer. The same check runs in
    /// the cloud, on the Mac and on the phone, which is how we know that they agree.
    /// </summary>
    public static class ReplayCheck
    {
        /// <summary>
        /// The state hash after the fixed run under <see cref="Simulation.RulesVersion"/>. When a
        /// change moves it, raise the rules version in the same commit. Never update it alone.
        /// </summary>
        public const ulong ExpectedHash = 0xabb714fcddcc9356UL;

        private const ulong Seed = 9;

        private static readonly FactRef PassportHeight = new FactRef(FactSource.Document, 0, FactField.Height);
        private static readonly FactRef FaceHeight = new FactRef(FactSource.Face, 0, FactField.Height);

        public static bool Passes() => Run() == ExpectedHash;

        public static ulong Run()
        {
            GameRules rules = FixedRules.Create();
            GameSession session = GameSession.Start(Seed, rules, new RunOptions(isFirstRun: true));
            session.Execute(new TakeSeal(0));
            session.Execute(new OpenPlatform());
            session.Execute(new CallNextPassenger());
            session.Execute(new Weigh());
            session.Execute(new OpenBag());
            session.Execute(new Cut(FaceDirection.Toward, 6, 9));

            // Go through a real save halfway, so packing and loading are covered too.
            session = GameSession.Resume(SaveCodec.Decode(SaveCodec.Encode(session.ToSave())), rules);
            session.Execute(new TakeXRay());
            session.Execute(new Ask(PassportHeight, FaceHeight));
            session.Execute(new Cite(PassportHeight, FaceHeight));
            session.Execute(new Stamp(Verdict.Pass));
            session.Execute(new CallNextPassenger());
            session.Execute(new Stamp(Verdict.Refuse));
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

            // Two are free, the third costs Pressure.
            session.Execute(new Reflip());
            session.Execute(new Reflip());
            session.Execute(new Reflip());
            return session.StateHash();
        }
    }
}
