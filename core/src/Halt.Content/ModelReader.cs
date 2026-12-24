#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;
using Halt.Core.Voxels;

namespace Halt.Content
{
    internal static class ModelReader
    {
        /// <summary>Returns null after reporting why the model cannot be used.</summary>
        public static ModelDefinition? Read(ObjectReader reader, string expectedId, string path, IReadOnlyDictionary<string, byte[]> files)
        {
            string id = reader.Text("id");
            if (id != expectedId)
            {
                reader.Report("The id must match the file name: \"" + expectedId + "\".");
            }

            int voxelMillimetres = reader.Number("voxel_mm", 1, 1000);
            var spaces = new List<ModelSpace>();
            foreach (ObjectReader entry in reader.PossiblyNoObjects("spaces"))
            {
                spaces.Add(ReadSpace(entry));
            }

            reader.Finish();
            VoxelVolume? volume = ReadVolume(reader, path.Substring(0, path.Length - ".json".Length) + ".vox", files);
            if (volume == null)
            {
                return null;
            }

            foreach (ModelSpace space in spaces)
            {
                if (space.Box.IsEmpty || !volume.Bounds.Contains(space.Box))
                {
                    reader.Report("The space \"" + space.Name + "\" is empty or sticks out of the model.");
                }
            }

            return new ModelDefinition(id, voxelMillimetres, volume, spaces);
        }

        private static ModelSpace ReadSpace(ObjectReader reader)
        {
            string name = reader.Text("name");
            bool isHiding = reader.Choice("kind", "items", "hiding") == "hiding";
            IReadOnlyList<int> low = reader.Numbers("low", 3, 0, VoxelVolume.MaxSide);
            IReadOnlyList<int> high = reader.Numbers("high", 3, 0, VoxelVolume.MaxSide);
            reader.Finish();
            if (high[0] < low[0] || high[1] < low[1] || high[2] < low[2])
            {
                reader.Report("\"high\" is below \"low\".");
                return new ModelSpace(name, isHiding, default);
            }

            return new ModelSpace(name, isHiding, new VoxelBox(low[0], low[1], low[2], high[0], high[1], high[2]));
        }

        private static VoxelVolume? ReadVolume(ObjectReader reader, string path, IReadOnlyDictionary<string, byte[]> files)
        {
            if (!files.TryGetValue(path, out byte[]? file))
            {
                reader.ReportFile(path, "The file is missing.");
                return null;
            }

            try
            {
                return VoxFile.Read(file);
            }
            catch (DataFormatException e)
            {
                reader.ReportFile(path, e.Message);
                return null;
            }
        }
    }
}
