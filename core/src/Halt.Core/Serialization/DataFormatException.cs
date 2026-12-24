#nullable enable
using System;

namespace Halt.Core.Serialization
{
    /// <summary>Stored bytes do not have the shape they should have.</summary>
    public sealed class DataFormatException : Exception
    {
        public DataFormatException(string message)
            : base(message)
        {
        }
    }
}
