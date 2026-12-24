#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace Halt.Content
{
    internal static class RigReader
    {
        private const int FullTurn = 360;

        /// <param name="models">Every model that loaded, by id.</param>
        public static RigDefinition Read(ObjectReader reader, string expectedId, IReadOnlyDictionary<string, ModelDefinition> models)
        {
            string id = reader.Text("id");
            if (id != expectedId)
            {
                reader.Report("The id must match the file name: \"" + expectedId + "\".");
            }

            var parts = new List<RigPart>();
            var places = new Dictionary<string, int>();
            foreach (ObjectReader entry in reader.Objects("parts"))
            {
                RigPart? part = ReadPart(entry, isRoot: places.Count == 0, places, models);
                if (part == null)
                {
                    continue;
                }

                if (parts.Count > 0 && part.Model.VoxelMillimetres != parts[0].Model.VoxelMillimetres)
                {
                    entry.Report("All parts of a rig need the same voxel size.");
                }

                parts.Add(part);
            }

            reader.Finish();
            return new RigDefinition(id, parts);
        }

        /// <summary>Returns null after reporting that the model is missing.</summary>
        private static RigPart? ReadPart(
            ObjectReader reader, bool isRoot, Dictionary<string, int> places, IReadOnlyDictionary<string, ModelDefinition> models)
        {
            string name = reader.Text("name");
            string modelId = reader.Text("model");
            int parent = -1;
            RigPoint joint = default;
            RigPoint pivot = default;
            RigTurn turnX = default;
            RigTurn turnY = default;
            RigTurn turnZ = default;
            if (!isRoot)
            {
                string parentName = reader.Text("parent");
                if (!places.TryGetValue(parentName, out parent))
                {
                    reader.Report("There is no part \"" + parentName + "\" above this one.");
                }

                joint = ReadPoint(reader, "joint");
                pivot = ReadPoint(reader, "pivot");
                if (reader.OptionalObject("turns") is { } turns)
                {
                    turnX = ReadTurn(turns, "x");
                    turnY = ReadTurn(turns, "y");
                    turnZ = ReadTurn(turns, "z");
                    turns.Finish();
                }
            }

            reader.Finish();
            if (!places.TryAdd(name, places.Count))
            {
                reader.Report("Two parts are called \"" + name + "\".");
            }

            if (!models.TryGetValue(modelId, out ModelDefinition? model))
            {
                reader.Report("There is no model \"" + modelId + "\".");
                return null;
            }

            return new RigPart(name, model, parent, joint, pivot, turnX, turnY, turnZ);
        }

        private static RigPoint ReadPoint(ObjectReader reader, string name)
        {
            IReadOnlyList<int> point = reader.Numbers(name, 3, 0, VoxelVolume.MaxSide);
            return new RigPoint(point[0], point[1], point[2]);
        }

        private static RigTurn ReadTurn(ObjectReader reader, string axis)
        {
            if (!reader.Has(axis))
            {
                return default;
            }

            IReadOnlyList<int> turn = reader.Numbers(axis, 2, -FullTurn, FullTurn);
            if (turn[0] > turn[1])
            {
                reader.Report("\"" + axis + "\" needs the lowest angle first.");
            }

            return new RigTurn(turn[0], turn[1]);
        }
    }
}
