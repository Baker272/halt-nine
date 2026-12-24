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
        /// The state hash after the fixed run. It changes only when the state layout or the
        /// rules in the fixed run change. Update it on purpose, never to silence a failure.
        /// </summary>
        public const ulong ExpectedHash = 0xb18372bb44708ee3UL;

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
