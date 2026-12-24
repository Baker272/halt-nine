#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Halt.Core.Serialization;

namespace Halt.Content
{
    /// <summary>All content files in one block, for builds that cannot read a folder.</summary>
    public static class ContentPack
    {
        public static byte[] Pack(IReadOnlyDictionary<string, byte[]> files)
        {
            var paths = new List<string>(files.Keys);
            paths.Sort(StringComparer.Ordinal);
            var writer = new StateWriter();
            writer.WriteInt(paths.Count);
            foreach (string path in paths)
            {
                writer.WriteString(path);
                writer.WriteBytes(files[path]);
            }

            return writer.ToArray();
        }

        /// <exception cref="DataFormatException">The bytes are not a content pack.</exception>
        public static IReadOnlyDictionary<string, byte[]> Unpack(byte[] pack)
        {
            var reader = new StateReader(pack);
            var files = new Dictionary<string, byte[]>();
            int count = reader.ReadCount(2 * sizeof(int));
            for (int i = 0; i < count; i++)
            {
                string path = reader.ReadString();
                files[path] = reader.ReadBytes();
            }

            reader.ExpectEnd();
            return files;
        }

        /// <summary>Reads every data file below a /content folder. Schemas and notes are left out.</summary>
        public static IReadOnlyDictionary<string, byte[]> ReadFolder(string folder)
        {
            var files = new Dictionary<string, byte[]>();
            foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                string path = Path.GetRelativePath(folder, file).Replace('\\', '/');
                bool isData = path.EndsWith(".json", StringComparison.Ordinal) || path.EndsWith(".vox", StringComparison.Ordinal);
                if (isData && !path.StartsWith("schemas/", StringComparison.Ordinal))
                {
                    files[path] = File.ReadAllBytes(file);
                }
            }

            return files;
        }
    }
}
