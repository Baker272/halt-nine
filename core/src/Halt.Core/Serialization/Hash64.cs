#nullable enable
namespace Halt.Core.Serialization
{
    /// <summary>FNV-1a, 64 bit. For spotting damage and differences, not for security.</summary>
    public static class Hash64
    {
        public static ulong Of(byte[] data)
        {
            unchecked
            {
                ulong hash = 14695981039346656037UL;
                foreach (byte value in data)
                {
                    hash = (hash ^ value) * 1099511628211UL;
                }

                return hash;
            }
        }
    }
}
