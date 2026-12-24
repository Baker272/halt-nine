#nullable enable
using System;

namespace Halt.Content
{
    internal sealed class JsonException : Exception
    {
        public JsonException(int line, string message)
            : base(message)
        {
            Line = line;
        }

        public int Line { get; }
    }
}
