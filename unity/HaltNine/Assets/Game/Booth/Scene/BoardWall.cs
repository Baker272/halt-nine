#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Voxels;
using HaltNine.Stage;
using HaltNine.Voxel;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The split-flap Board on the wall. Every flap is dark and worn, with its sign and number in the
    /// colour of old paper and one thin strip of the suit's colour. All colours are in this file.
    /// </summary>
    internal sealed class BoardWall : MonoBehaviour
    {
        private const string FlapBody = "stone_dark";
        private const string Ink = "blank_stock";
        private const string Rim = "brass";
        private const string PinHead = "enamel_signal_red";
        private const int FirstColumn = 13;
        private const int FirstRow = 13;
        private const int ColumnStep = 36;
        private const int RowStep = 46;
        private const int FlapWidth = 32;
        private const int FlapHeight = 42;
        private const int FlapDepth = 5;
        private const float FlapFront = 3f;
        private const float RaisedBy = 0.011f;

        private readonly Dictionary<(Flap? Flap, bool Pinned, bool Locked), Mesh> _meshes = new Dictionary<(Flap?, bool, bool), Mesh>();
        private readonly MeshFilter[] _flaps = new MeshFilter[BoardGrid.Cells];
        private readonly Spring[] _raise = new Spring[BoardGrid.Cells];
        private readonly Spring[] _turn = new Spring[BoardGrid.Cells];
        private readonly Flap?[] _shown = new Flap?[BoardGrid.Cells];
        private Shelf _shelf = null!;

        /// <param name="place">The lower left corner of the frame at its front.</param>
        public static BoardWall Create(Shelf shelf, Transform parent, Vector3 place)
        {
            var holder = new GameObject("Board");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = place;
            var board = holder.AddComponent<BoardWall>();
            board._shelf = shelf;
            shelf.Put("Frame", shelf.Model("booth_board_frame").Volume, 5, Vector3.zero, holder.transform, Vector3.zero);
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                var flap = new GameObject("Flap " + cell, typeof(MeshFilter), typeof(MeshRenderer));
                flap.transform.SetParent(holder.transform, false);
                flap.GetComponent<MeshRenderer>().sharedMaterial = shelf.Look.VoxelMaterial;
                board._flaps[cell] = flap.GetComponent<MeshFilter>();
                board._raise[cell] = new Spring(5f, 0.6f, 0.00005f);
                board._turn[cell] = new Spring(3.2f, 0.45f, 0.05f);
                board.Place(cell);
            }

            return board;
        }

        /// <param name="raised">Cells that belong to a pattern and stand out from the others.</param>
        public void Show(BoardView board, ICollection<int> raised, bool atOnce)
        {
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                CellView view = board.Cells[cell];
                _flaps[cell].sharedMesh = MeshOf(view.Flap, view.IsPinned, view.IsLocked);
                if (!Nullable.Equals(_shown[cell], view.Flap))
                {
                    _shown[cell] = view.Flap;

                    // The new side comes round from above, column by column.
                    _turn[cell].JumpTo(80f + (cell % BoardGrid.Columns * 14f));
                    _turn[cell].Target = 0f;
                }

                _raise[cell].Target = raised.Contains(cell) ? RaisedBy : 0f;
                if (atOnce)
                {
                    _raise[cell].Finish();
                    _turn[cell].Finish();
                }

                Place(cell);
            }
        }

        public bool TryTap(Ray ray, out int cell)
        {
            cell = -1;
            var plane = new Plane(transform.forward, transform.TransformPoint(new Vector3(0f, 0f, FlapFront * Shelf.Voxel)));
            if (!plane.Raycast(ray, out float distance))
            {
                return false;
            }

            Vector3 at = transform.InverseTransformPoint(ray.GetPoint(distance)) / Shelf.Voxel;
            int column = Mathf.FloorToInt((at.x - FirstColumn + ((ColumnStep - FlapWidth) / 2f)) / ColumnStep);
            int fromBelow = Mathf.FloorToInt((at.y - FirstRow + ((RowStep - FlapHeight) / 2f)) / RowStep);
            if (column < 0 || column >= BoardGrid.Columns || fromBelow < 0 || fromBelow >= BoardGrid.Rows)
            {
                return false;
            }

            cell = BoardGrid.CellAt(BoardGrid.Rows - 1 - fromBelow, column);
            return true;
        }

        private void Update()
        {
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                if (!_raise[cell].IsStill || !_turn[cell].IsStill)
                {
                    _raise[cell].Tick(Time.deltaTime);
                    _turn[cell].Tick(Time.deltaTime);
                    Place(cell);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _meshes.Values)
            {
                Destroy(mesh);
            }
        }

        // The origin of a flap is the middle of its axle.
        private void Place(int cell)
        {
            int column = cell % BoardGrid.Columns;
            int fromBelow = BoardGrid.Rows - 1 - BoardGrid.RowOf(cell);
            var axle = new Vector3(
                FirstColumn + (column * ColumnStep) + (FlapWidth / 2f), FirstRow + (fromBelow * RowStep) + (FlapHeight / 2f), FlapFront + (FlapDepth / 2f));
            Transform flap = _flaps[cell].transform;
            flap.localPosition = (axle * Shelf.Voxel) - new Vector3(0f, 0f, _raise[cell].Value);
            flap.localRotation = Quaternion.Euler(Mathf.Clamp(_turn[cell].Value, -89f, 89f), 0f, 0f);
        }

        private Mesh MeshOf(Flap? flap, bool isPinned, bool isLocked)
        {
            if (!_meshes.TryGetValue((flap, isPinned, isLocked), out Mesh? mesh))
            {
                mesh = VoxelMeshBuilder.Build(
                    Draw(flap, isPinned, isLocked), _shelf.Palette, Shelf.Voxel, new Vector3(FlapWidth / 2f, FlapHeight / 2f, FlapDepth / 2f));
                _meshes.Add((flap, isPinned, isLocked), mesh);
            }

            return mesh;
        }

        private VoxelVolume Draw(Flap? flap, bool isPinned, bool isLocked)
        {
            const int Seam = 20;
            var volume = new VoxelVolume(FlapWidth, FlapHeight, FlapDepth);
            byte body = _shelf.Material(FlapBody);
            volume.Fill(new VoxelBox(0, 0, 1, FlapWidth, Seam, FlapDepth), body);
            volume.Fill(new VoxelBox(0, Seam + 1, 1, FlapWidth, FlapHeight, FlapDepth), body);
            volume.Fill(new VoxelBox(0, Seam, 2, FlapWidth, Seam + 1, FlapDepth), body);
            if (isLocked)
            {
                byte rim = _shelf.Material(Rim);
                volume.Fill(new VoxelBox(0, 0, 0, 2, FlapHeight, 1), rim);
                volume.Fill(new VoxelBox(FlapWidth - 2, 0, 0, FlapWidth, FlapHeight, 1), rim);
                volume.Fill(new VoxelBox(0, 0, 0, FlapWidth, 2, 1), rim);
                volume.Fill(new VoxelBox(0, FlapHeight - 2, 0, FlapWidth, FlapHeight, 1), rim);
            }

            if (flap is { } shown)
            {
                byte ink = _shelf.Material(Ink);
                Signs.Paint(volume, Signs.Of(shown.Suit), 8, Seam + 3, ink);
                if (shown.Suit != Suit.Soot)
                {
                    volume.Fill(new VoxelBox(5, 3, 0, FlapWidth - 5, 5, 1), _shelf.Material(StripOf(shown.Suit)));
                    PaintNumber(volume, shown.Value, 7, ink);
                }
            }

            if (isPinned)
            {
                volume.Fill(new VoxelBox((FlapWidth / 2) - 2, FlapHeight - 5, 0, (FlapWidth / 2) + 2, FlapHeight - 1, 1), _shelf.Material(PinHead));
            }

            return volume;
        }

        private static void PaintNumber(VoxelVolume volume, int value, int bottom, byte ink)
        {
            string text = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            VoxelVolume letters = PixelLettering.Build(new[] { text }, text.Length, 1);
            int left = (FlapWidth - ((letters.SizeX - 1) * 2)) / 2;
            for (int x = 0; x < letters.SizeX; x++)
            {
                for (int y = 0; y < letters.SizeY; y++)
                {
                    if (letters[x, y, 0] != VoxelVolume.Air)
                    {
                        int atX = left + (x * 2);
                        int atY = bottom + ((y - (letters.SizeY - 5)) * 2);
                        volume.Fill(new VoxelBox(atX, atY, 0, atX + 2, atY + 2, 1), ink);
                    }
                }
            }
        }

        private static string StripOf(Suit suit) => suit switch
        {
            Suit.Paper => "painted_wood_blue",
            Suit.Goods => "preserved_fruit",
            Suit.Body => "wool_rose",
            Suit.Word => "sealing_wax_jade",
            _ => "straw",
        };
    }
}
