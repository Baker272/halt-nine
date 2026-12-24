#nullable enable
using System.Collections.Generic;
using System.Globalization;
using Halt.Core.Voxels;

namespace Halt.Content
{
    internal static class MaterialReader
    {
        public static MaterialTable Read(ObjectReader reader)
        {
            var materials = new List<VoxelMaterial>();
            var ids = new HashSet<int>();
            var keys = new HashSet<string>();
            foreach (ObjectReader entry in reader.Objects("materials"))
            {
                VoxelMaterial material = ReadMaterial(entry);
                if (!keys.Add(material.Key))
                {
                    entry.Report("The key \"" + material.Key + "\" is used twice.");
                }
                else if (!ids.Add(material.Id))
                {
                    entry.Report("Id " + material.Id + " is used twice.");
                }
                else
                {
                    materials.Add(material);
                }
            }

            reader.Finish();
            return new MaterialTable(materials);
        }

        private static VoxelMaterial ReadMaterial(ObjectReader reader)
        {
            var id = (byte)reader.Number("id", 1, byte.MaxValue);
            string key = reader.Text("key");
            Rgb dark = Colour(reader, "dark");
            Rgb middle = Colour(reader, "middle");
            Rgb light = Colour(reader, "light");
            byte smoothness = Level(reader, "smoothness");
            byte metallic = Level(reader, "metallic");
            byte glow = Level(reader, "glow");
            byte density = Level(reader, "density");
            byte ultraviolet = Level(reader, "ultraviolet");
            byte hardness = Level(reader, "hardness");
            string sound = reader.Text("sound");
            string contraband = reader.Choice("contraband", "none", "a", "b", "c");
            reader.Finish();
            return new VoxelMaterial(
                id, key, dark, middle, light, smoothness, metallic, glow, density, ultraviolet, hardness, sound, ClassOf(contraband));
        }

        private static byte Level(ObjectReader reader, string name) => (byte)reader.Number(name, 0, byte.MaxValue);

        private static Rgb Colour(ObjectReader reader, string name)
        {
            string text = reader.Text(name);
            if (text.Length == 7 && text[0] == '#' &&
                int.TryParse(text.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value))
            {
                return new Rgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
            }

            reader.Report("\"" + name + "\" must be a colour like #F2B84B.");
            return default;
        }

        private static ContrabandClass ClassOf(string name)
        {
            switch (name)
            {
                case "a":
                    return ContrabandClass.A;
                case "b":
                    return ContrabandClass.B;
                case "c":
                    return ContrabandClass.C;
                default:
                    return ContrabandClass.None;
            }
        }
    }
}
