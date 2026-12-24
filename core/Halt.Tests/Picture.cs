#nullable enable
using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Halt.Core.Serialization;
using Halt.Core.Voxels;

namespace Halt.Tests
{
    /// <summary>
    /// Writes out every public property of a view, all the way down. Two views with the same text
    /// tell the player the same, so tests can compare whole Observations.
    /// </summary>
    internal static class Picture
    {
        public static string Of(object? value)
        {
            var text = new StringBuilder();
            Add(text, value, "");
            return text.ToString();
        }

        private static void Add(StringBuilder text, object? value, string path)
        {
            switch (value)
            {
                case null:
                    text.Append(path).Append(" = none\n");
                    break;
                case VoxelVolume volume:
                    var writer = new StateWriter();
                    volume.Write(writer);
                    text.Append(path).Append(" = volume ").Append(Hash64.Of(writer.ToArray())).Append('\n');
                    break;
                case XRayPlate plate:
                    text.Append(path).Append(" = plate ").Append(HashOf(plate)).Append('\n');
                    break;
                case string _:
                case Enum _:
                case IFormattable _:
                case bool _:
                    text.Append(path).Append(" = ").Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append('\n');
                    break;
                case IEnumerable list:
                    int count = 0;
                    foreach (object? item in list)
                    {
                        Add(text, item, path + "[" + count++ + "]");
                    }

                    text.Append(path).Append(" has ").Append(count).Append('\n');
                    break;
                default:
                    foreach (PropertyInfo property in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name, StringComparer.Ordinal))
                    {
                        Add(text, property.GetValue(value), path + "." + property.Name);
                    }

                    break;
            }
        }

        private static ulong HashOf(XRayPlate plate)
        {
            var writer = new StateWriter();
            for (int slice = 0; slice <= plate.Slices; slice++)
            {
                for (int y = 0; y < plate.Height; y++)
                {
                    for (int x = 0; x < plate.Width; x++)
                    {
                        writer.WriteInt(plate.Density(x, y, 0, slice));
                    }
                }
            }

            return Hash64.Of(writer.ToArray());
        }
    }
}
