#nullable enable
using Halt.Core.Commands;
using Halt.Core.Rules;
using Halt.Core.Saves;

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
        public const ulong ExpectedHash = 0x6776b41035aa0119UL;

        private const ulong Seed = 9;

        public static bool Passes() => Run() == ExpectedHash;

        public static ulong Run()
        {
            // Frozen numbers, so tuning the real content never moves the answer.
            var rules = new GameRules(new DeskRules(11, 2, new[] { 4, 5, 5, 6, 6, 6 }), contentHash: 1);

            GameSession session = GameSession.Start(Seed, rules);
            session.Execute(new CallNextPassenger());
            session.Execute(new CallNextPassenger());

            // Go through a real save halfway, so packing and replaying are covered too.
            session = GameSession.Resume(SaveCodec.Decode(SaveCodec.Encode(session.ToSave())), rules);
            session.Execute(new CallNextPassenger());
            return session.StateHash();
        }
    }
}
