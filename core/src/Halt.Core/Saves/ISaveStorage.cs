#nullable enable
namespace Halt.Core.Saves
{
    /// <summary>Named blocks of bytes that survive the app being killed.</summary>
    public interface ISaveStorage
    {
        /// <summary>Returns null when there is nothing under this name.</summary>
        byte[]? Read(string name);

        /// <summary>Replaces the whole block or leaves the old one untouched. Never half of each.</summary>
        void Write(string name, byte[] data);
    }
}
