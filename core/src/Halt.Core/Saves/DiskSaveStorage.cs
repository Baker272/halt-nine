#nullable enable
using System.IO;

namespace Halt.Core.Saves
{
    /// <summary>Keeps saves as files in one folder.</summary>
    public sealed class DiskSaveStorage : ISaveStorage
    {
        private readonly string _folder;

        public DiskSaveStorage(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(folder);
        }

        public byte[]? Read(string name)
        {
            string path = Path.Combine(_folder, name);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }

        public void Write(string name, byte[] data)
        {
            string path = Path.Combine(_folder, name);
            string temporary = path + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(data, 0, data.Length);
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
            }
            else
            {
                File.Move(temporary, path);
            }
        }
    }
}
