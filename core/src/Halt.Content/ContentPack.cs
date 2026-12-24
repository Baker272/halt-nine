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
        public static byte[] Pack(IReadOnlyDictionary<string, string> files)
        {
            var paths = new List<string>(files.Keys);
            paths.Sort(StringComparer.Ordinal);
            var writer = new StateWriter();
            writer.WriteInt(paths.Count);
            foreach (string path in paths)
            {
                writer.WriteString(path);
                writer.WriteString(files[path]);
            }

            return writer.ToArray();
        }

        /// <exception cref="DataFormatException">The bytes are not a content pack.</exception>
        public static IReadOnlyDictionary<string, string> Unpack(byte[] pack)
        {
            var reader = new StateReader(pack);
            var files = new Dictionary<string, string>();
            int count = reader.ReadCount(2 * sizeof(int));
            for (int i = 0; i < count; i++)
            {
                string path = reader.ReadString();
                files[path] = reader.ReadString();
            }

            reader.ExpectEnd();
            return files;
        }

        /// <summary>Reads every JSON file below a /content folder, except the schemas.</summary>
        public static IReadOnlyDictionary<string, string> ReadFolder(string folder)
        {
            var files = new Dictionary<string, string>();
            foreach (string file in Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories))
            {
                string path = Path.GetRelativePath(folder, file).Replace('\\', '/');
                if (!path.StartsWith("schemas/", StringComparison.Ordinal))
                {
                    files[path] = File.ReadAllText(file).Replace("\r\n", "\n");
                }
            }

            return files;
        }
    }
}
