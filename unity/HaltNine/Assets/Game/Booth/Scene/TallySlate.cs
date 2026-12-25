#nullable enable
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The conductor's tally in chalk: one row for papers, bags and stories, with a stroke for each
    /// passenger who has something wrong there. A closed case leaves a smudge. A row with nothing left gets
    /// a tick, because looking there would only waste Pressure.
    /// </summary>
    internal sealed class TallySlate : MonoBehaviour
    {
        private const int Width = 52;
        private const int RowHeight = 18;
        private const int Rim = 3;
        private const int StrokesFrom = 23;
        private const int StrokeStep = 4;
        private const int MostStrokes = 6;

        private Shelf _shelf = null!;
        private VoxelProp? _shown;
        private string _drawn = "";

        /// <param name="place">The lower left corner of its frame.</param>
        public static TallySlate Create(Shelf shelf, Transform parent, Vector3 place)
        {
            var holder = new GameObject("Tally Slate");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = place;
            var slate = holder.AddComponent<TallySlate>();
            slate._shelf = shelf;
            return slate;
        }

        /// <param name="tally">Null while no train is there. The slate is clean then.</param>
        public void Show(TallyView? tally)
        {
            string wanted = tally == null ? "clean" : string.Join(" ", tally.Rows.Select(row => row.Suit + "/" + row.Count + "/" + row.Left));
            if (wanted == _drawn)
            {
                return;
            }

            _drawn = wanted;
            if (_shown != null)
            {
                Destroy(_shown.gameObject);
            }

            _shown = _shelf.Put("Slate", Draw(tally), 5, Vector3.zero, transform, Vector3.zero);
        }

        private VoxelVolume Draw(TallyView? tally)
        {
            int rows = tally?.Rows.Count ?? 3;
            var slate = new VoxelVolume(Width, (rows * RowHeight) + (2 * Rim), 4);
            byte chalk = _shelf.Material("blank_stock");
            byte faint = _shelf.Material("steel");
            slate.Fill(slate.Bounds, _shelf.Material("wood"));
            slate.Fill(new VoxelBox(Rim, Rim, 0, Width - Rim, slate.SizeY - Rim, 1), VoxelVolume.Air);
            slate.Fill(new VoxelBox(Rim, Rim, 1, Width - Rim, slate.SizeY - Rim, 2), _shelf.Material("stone_dark"));
            for (int i = 0; tally != null && i < rows; i++)
            {
                TallyRow row = tally.Rows[i];
                int low = Rim + ((rows - 1 - i) * RowHeight) + 1;
                Write(slate, Signs.Of(row.Suit), Rim + 1, low, row.Left > 0 ? chalk : faint);
                if (row.Left == 0)
                {
                    Tick(slate, StrokesFrom, low + 3, chalk);
                    continue;
                }

                for (int stroke = 0; stroke < row.Count && stroke < MostStrokes; stroke++)
                {
                    int x = StrokesFrom + (stroke * StrokeStep);
                    slate.Fill(new VoxelBox(x, low + 2, 1, x + 2, low + 14, 2), stroke < row.Left ? chalk : faint);
                }
            }

            return slate;
        }

        private static void Write(VoxelVolume slate, Texture2D sign, int atX, int atY, byte chalk)
        {
            for (int x = 0; x < 16; x++)
            {
                for (int y = 0; y < 16; y++)
                {
                    if (Signs.HasDot(sign, x, y))
                    {
                        slate[atX + x, atY + y, 1] = chalk;
                    }
                }
            }
        }

        private static void Tick(VoxelVolume slate, int atX, int atY, byte chalk)
        {
            for (int i = 0; i < 11; i++)
            {
                int y = i < 4 ? 4 - i : i - 2;
                slate.Fill(new VoxelBox(atX + i, atY + y, 1, atX + i + 1, atY + y + 2, 2), chalk);
            }
        }
    }
}
