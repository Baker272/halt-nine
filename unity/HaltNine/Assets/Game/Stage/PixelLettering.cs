#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace HaltNine.Stage
{
    /// <summary>Our own 3 x 5 lettering, built from voxels, so the first build needs no font file.</summary>
    public static class PixelLettering
    {
        private const int LetterWidth = 3;
        private const int LetterHeight = 5;
        private const int Advance = LetterWidth + 1;
        private const int LineHeight = LetterHeight + 3;

        // Five rows from the top, three bits each.
        private static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
        {
            ['0'] = "75557", ['1'] = "26227", ['2'] = "71747", ['3'] = "71317", ['4'] = "55711",
            ['5'] = "74717", ['6'] = "74757", ['7'] = "71122", ['8'] = "75757", ['9'] = "75717",
            ['A'] = "25755", ['B'] = "65656", ['C'] = "34443", ['D'] = "65556", ['E'] = "74647",
            ['F'] = "74644", ['G'] = "34553", ['H'] = "55755", ['I'] = "72227", ['J'] = "11152",
            ['K'] = "55655", ['L'] = "44447", ['M'] = "57755", ['N'] = "65555", ['O'] = "25552",
            ['P'] = "65644", ['Q'] = "25573", ['R'] = "65655", ['S'] = "34216", ['T'] = "72222",
            ['U'] = "55557", ['V'] = "55552", ['W'] = "55775", ['X'] = "55255", ['Y'] = "55222",
            ['Z'] = "71247", ['.'] = "00002", [':'] = "02020", [' '] = "00000",
        };

        /// <summary>One voxel deep. Lines run from the top down.</summary>
        public static VoxelVolume Build(IReadOnlyList<string> lines, int columns, byte material)
        {
            var volume = new VoxelVolume(columns * Advance, lines.Count * LineHeight, 1);
            for (int line = 0; line < lines.Count; line++)
            {
                int top = volume.SizeY - 1 - (line * LineHeight);
                for (int column = 0; column < lines[line].Length && column < columns; column++)
                {
                    string rows = Letters[lines[line][column]];
                    for (int row = 0; row < LetterHeight; row++)
                    {
                        int bits = rows[row] - '0';
                        for (int x = 0; x < LetterWidth; x++)
                        {
                            if ((bits & (1 << (LetterWidth - 1 - x))) != 0)
                            {
                                volume[(column * Advance) + x, top - row, 0] = material;
                            }
                        }
                    }
                }
            }

            return volume;
        }
    }
}
