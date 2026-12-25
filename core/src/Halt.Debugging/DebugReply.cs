#nullable enable
namespace Halt.Debugging
{
    /// <summary>What the console answers to one line.</summary>
    public readonly struct DebugReply
    {
        private DebugReply(bool worked, string text)
        {
            Worked = worked;
            Text = text;
        }

        public bool Worked { get; }

        public string Text { get; }

        public static DebugReply Done(string text) => new DebugReply(true, text);

        public static DebugReply Failed(string text) => new DebugReply(false, text);
    }
}
