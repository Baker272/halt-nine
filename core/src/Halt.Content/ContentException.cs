#nullable enable
using System;
using System.Collections.Generic;

namespace Halt.Content
{
    /// <summary>The content has mistakes. Lists all of them, each with its file and line.</summary>
    public sealed class ContentException : Exception
    {
        public ContentException(IReadOnlyList<string> problems)
            : base(string.Join("\n", problems))
        {
            Problems = problems;
        }

        public IReadOnlyList<string> Problems { get; }
    }
}
