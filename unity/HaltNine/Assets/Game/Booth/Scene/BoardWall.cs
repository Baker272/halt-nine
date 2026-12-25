#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Flow;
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

        // A glass tube on the lower rail of the frame. It is full when the Duty is made.
        private const int GaugeLeft = 14;
        private const int GaugeBottom = 3;
        private const int GaugeWidth = 174;
        private const int GaugeHeight = 7;
        private const int GaugeRoom = GaugeWidth - 4;
        private const float SlapPerColumn = 0.05f;

        private readonly Dictionary<(Flap? Flap, bool Pinned, bool Locked), Mesh> _meshes = new Dictionary<(Flap?, bool, bool), Mesh>();
        private readonly MeshFilter[] _flaps = new MeshFilter[BoardGrid.Cells];
        private readonly Spring[] _raise = new Spring[BoardGrid.Cells];
        private readonly Spring[] _turn = new Spring[BoardGrid.Cells];
        private readonly Spring[] _kick = new Spring[BoardGrid.Cells];
        private readonly Flap?[] _shown = new Flap?[BoardGrid.Cells];
        private readonly Turning?[] _turning = new Turning?[BoardGrid.Cells];
        private readonly System.Random _random = new System.Random(5);
        private readonly Spring _gauge = new Spring(3f, 0.8f, 0.002f);
        private readonly List<GameObject> _tags = new List<GameObject>();
        private Transform _gaugeFill = null!;
        private float _slap = float.MaxValue;
        private bool _isWaving;
        private Shelf _shelf = null!;

        /// <summary>A flap passed, with how many have landed so far.</summary>
        public event Action<int>? Passed;

        /// <summary>A cell came to rest.</summary>
        public event Action<int>? Landed;

        /// <summary>A cell that could finish something big hangs for a moment.</summary>
        public event Action? Hesitated;

        /// <summary>All cells have come to rest.</summary>
        public event Action? WaveDone;

        public bool IsWaving => _isWaving;

        /// <param name="place">The lower left corner of the frame at its front.</param>
        public static BoardWall Create(Shelf shelf, Transform parent, Vector3 place)
        {
            var holder = new GameObject("Board");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = place;
            var board = holder.AddComponent<BoardWall>();
            board._shelf = shelf;
            shelf.Put("Frame", shelf.Model("booth_board_frame").Volume, 5, Vector3.zero, holder.transform, Vector3.zero);
            board.BuildGauge();
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                var flap = new GameObject("Flap " + cell, typeof(MeshFilter), typeof(MeshRenderer));
                flap.transform.SetParent(holder.transform, false);
                flap.GetComponent<MeshRenderer>().sharedMaterial = shelf.Look.VoxelMaterial;
                board._flaps[cell] = flap.GetComponent<MeshFilter>();
                board._raise[cell] = new Spring(5f, 0.6f, 0.00005f);
                board._turn[cell] = new Spring(5.5f, 0.32f, 0.05f);
                board._kick[cell] = new Spring(6f, 0.3f, 0.00005f);
                board.Place(cell);
            }

            return board;
        }

        /// <param name="raised">Cells that belong to a pattern and stand out from the others.</param>
        public void Show(BoardView board, ICollection<int> raised, bool atOnce)
        {
            if (_isWaving)
            {
                EndWave();
            }

            FillGauge(board.Total.Value, board.Duty, atOnce);
            HangTags(board.ExhibitsLeft);
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                CellView view = board.Cells[cell];
                _flaps[cell].sharedMesh = MeshOf(view.Flap, view.IsPinned, view.IsLocked);
                if (!Nullable.Equals(_shown[cell], view.Flap))
                {
                    _shown[cell] = view.Flap;

                    // Pins and cleared cells turn over once. A pull goes through StartWave.
                    _turn[cell].JumpTo(Options.ReducedMotion ? 0f : 80f);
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

        /// <summary>
        /// Every cell that turned runs through its flaps and slaps home, from left to right. A cell that
        /// could finish a big pattern with those already lying hangs for 300 ms first, whatever it shows.
        /// </summary>
        public void StartWave(IReadOnlyList<int> cells, BoardView board)
        {
            const float FirstLanding = 0.42f;
            const float PerColumn = 0.17f;
            const float PerRow = 0.05f;
            const float Hesitation = 0.3f;

            var suits = new Suit?[BoardGrid.Cells];
            for (int cell = 0; cell < suits.Length; cell++)
            {
                suits[cell] = cells.Contains(cell) ? null : board.Cells[cell].Flap?.Suit;
            }

            float late = 0f;
            foreach (int cell in cells.OrderBy(c => (c % BoardGrid.Columns * BoardGrid.Rows) + BoardGrid.RowOf(c)))
            {
                bool hangs = BigChance.IsAt(cell, suits);
                late += hangs ? Hesitation : 0f;
                float landing = FirstLanding + (cell % BoardGrid.Columns * PerColumn) + (BoardGrid.RowOf(cell) * PerRow) + late;
                _turning[cell] = new Turning(landing, hangs ? landing - Hesitation : landing, board.Cells[cell]);
                suits[cell] = board.Cells[cell].Flap?.Suit;
                _shown[cell] = board.Cells[cell].Flap;
                _raise[cell].Target = 0f;
            }

            _isWaving = cells.Count > 0;
        }

        /// <summary>Shows a board that was scored, while its maths counts up.</summary>
        public void ShowScored(IReadOnlyList<CellFlap> cells)
        {
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                _shown[cell] = cells[cell].Flap;
                _flaps[cell].sharedMesh = MeshOf(cells[cell].Flap, cells[cell].IsPinned, false);
                _raise[cell].Target = 0f;
            }
        }

        /// <summary>The best board of the day, for its end. The Evidence that carried it stands out.</summary>
        public void ShowBest(BoardView board, BestPullView best)
        {
            if (_isWaving)
            {
                EndWave();
            }

            ShowScored(best.Result.Cells);
            FillGauge(board.Total.Value, board.Duty, atOnce: true);
            HangTags(0);
            if (best.Carrier is { } carrier)
            {
                // The brass rim that otherwise says that a flap is kept.
                CellFlap shown = best.Result.Cells[carrier.Cell];
                _flaps[carrier.Cell].sharedMesh = MeshOf(shown.Flap, shown.IsPinned, isLocked: true);
                _raise[carrier.Cell].Target = RaisedBy;
            }
        }

        /// <summary>One step of the count-up: these cells stand out, and one of them gets a tap.</summary>
        public void Count(IReadOnlyList<int> cells, bool isPattern)
        {
            foreach (int cell in cells)
            {
                if (isPattern)
                {
                    _raise[cell].Target = RaisedBy;
                }
                else
                {
                    _kick[cell].Kick(0.42f);
                }
            }
        }

        /// <summary>How much of today's Duty is made. It ends at full, whatever comes on top.</summary>
        public void FillGauge(long made, long duty, bool atOnce)
        {
            _gauge.Target = duty <= 0 ? 0f : Mathf.Clamp01((float)((double)made / duty)) * GaugeRoom;
            if (atOnce)
            {
                _gauge.Finish();
            }

            PoseGauge();
        }

        /// <summary>For tests: how full the gauge is or will be, from 0 to 1.</summary>
        internal float GaugeTarget => _gauge.Target / GaugeRoom;

        /// <summary>The whole Board slaps once, from left to right. Nothing on it changes.</summary>
        public void Slap()
        {
            if (!Options.ReducedMotion)
            {
                _slap = 0f;
            }
        }

        /// <summary>Everything lands at once.</summary>
        public void EndWave()
        {
            for (int cell = 0; cell < _turning.Length; cell++)
            {
                if (_turning[cell] is { } turning)
                {
                    _flaps[cell].sharedMesh = MeshOf(turning.Final.Flap, turning.Final.IsPinned, turning.Final.IsLocked);
                    _turn[cell].Finish();
                    _turning[cell] = null;
                }
            }

            if (_isWaving)
            {
                _isWaving = false;
                WaveDone?.Invoke();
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
            if (_isWaving)
            {
                MoveWave(Time.deltaTime);
            }

            if (!_gauge.IsStill)
            {
                _gauge.Tick(Time.deltaTime);
                PoseGauge();
            }

            MoveSlap(Time.deltaTime);
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                if (!_raise[cell].IsStill || !_turn[cell].IsStill || !_kick[cell].IsStill)
                {
                    _raise[cell].Tick(Time.deltaTime);
                    _kick[cell].Tick(Time.deltaTime);
                    _turn[cell].Tick(Time.deltaTime);
                    Place(cell);
                }
            }
        }

        private void MoveSlap(float seconds)
        {
            if (_slap > SlapPerColumn * BoardGrid.Columns)
            {
                return;
            }

            float before = _slap;
            _slap += seconds;
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                int column = cell % BoardGrid.Columns;
                if (column * SlapPerColumn >= before && column * SlapPerColumn < _slap)
                {
                    _turn[cell].JumpTo(48f);
                    _turn[cell].Target = 0f;
                    if (cell < BoardGrid.Columns)
                    {
                        Passed?.Invoke(column * BoardGrid.Rows);
                    }
                }
            }
        }

        /// <summary>One paper tag on the left rail for each Exhibit that is still free.</summary>
        private void HangTags(int exhibits)
        {
            const int Most = 4;
            const int Highest = 128;
            const int Step = 32;
            while (_tags.Count < exhibits && _tags.Count < Most)
            {
                var tag = new VoxelVolume(11, 26, 1);
                byte paper = _shelf.Material(Ink);
                byte ink = _shelf.Material("leather_oxblood");
                tag.Fill(new VoxelBox(0, 0, 0, 11, 20, 1), ink);
                tag.Fill(new VoxelBox(2, 20, 0, 9, 22, 1), ink);
                tag.Fill(new VoxelBox(1, 1, 0, 10, 19, 1), paper);
                tag.Fill(new VoxelBox(3, 19, 0, 8, 21, 1), paper);
                tag[5, 18, 0] = VoxelVolume.Air;
                tag.Fill(new VoxelBox(5, 19, 0, 6, 26, 1), _shelf.Material("tarnished_brass"));
                tag.Fill(new VoxelBox(3, 11, 0, 8, 13, 1), ink);
                tag.Fill(new VoxelBox(3, 7, 0, 8, 9, 1), ink);
                VoxelProp hung = _shelf.Put(
                    "Exhibit Tag", tag, 5, Vector3.zero, transform, new Vector3(1f, Highest - (_tags.Count * Step), 0f) * Shelf.Voxel);
                _tags.Add(hung.gameObject);
            }

            for (int i = 0; i < _tags.Count; i++)
            {
                _tags[i].SetActive(i < exhibits);
            }
        }

        private void BuildGauge()
        {
            var place = new Vector3(GaugeLeft, GaugeBottom, 0f);
            var trough = new VoxelVolume(GaugeWidth, GaugeHeight, 2);
            trough.Fill(trough.Bounds, _shelf.Material("tarnished_brass"));
            trough.Fill(new VoxelBox(2, 2, 0, GaugeWidth - 2, GaugeHeight - 2, 2), VoxelVolume.Air);
            trough.Fill(new VoxelBox(2, 2, 1, GaugeWidth - 2, GaugeHeight - 2, 2), _shelf.Material(FlapBody));
            _shelf.Put("Gauge", trough, 5, Vector3.zero, transform, place * Shelf.Voxel);

            // One voxel wide, and stretched by whole voxels.
            var fill = new VoxelVolume(1, GaugeHeight - 4, 1);
            fill.Fill(fill.Bounds, _shelf.Material("cotton_ochre"));
            _gaugeFill = _shelf.Put("Gauge Fill", fill, 5, Vector3.zero, transform, (place + new Vector3(2f, 2f, 0f)) * Shelf.Voxel).transform;
            PoseGauge();
        }

        private void PoseGauge()
        {
            int full = Mathf.Clamp(Mathf.FloorToInt(_gauge.Value + 0.001f), 0, GaugeRoom);
            _gaugeFill.gameObject.SetActive(full > 0);
            _gaugeFill.localScale = new Vector3(Mathf.Max(1, full), 1f, 1f);
        }

        private void MoveWave(float seconds)
        {
            const float FlapSeconds = 0.062f;
            int still = 0;
            for (int cell = 0; cell < _turning.Length; cell++)
            {
                if (!(_turning[cell] is { } turning))
                {
                    still++;
                    continue;
                }

                turning.Seconds += seconds;
                if (turning.Seconds >= turning.Landing)
                {
                    _flaps[cell].sharedMesh = MeshOf(turning.Final.Flap, turning.Final.IsPinned, turning.Final.IsLocked);
                    _turn[cell].JumpTo(70f);
                    _turn[cell].Target = 0f;
                    _turning[cell] = null;
                    still++;
                    Landed?.Invoke(cell);
                }
                else if (turning.Seconds >= turning.Hanging)
                {
                    if (!turning.HasHung)
                    {
                        turning.HasHung = true;
                        Hesitated?.Invoke();
                    }

                    // It leans over the edge and cannot decide.
                    _turn[cell].JumpTo(38f + (Mathf.Sin(turning.Seconds * 46f) * 5f));
                    Place(cell);
                }
                else if (turning.Seconds >= turning.NextFlap)
                {
                    turning.NextFlap = turning.Seconds + FlapSeconds;
                    var suit = (Suit)(1 + _random.Next(5));
                    _flaps[cell].sharedMesh = MeshOf(new Flap(suit, 1 + _random.Next(6)), false, false);
                    _turn[cell].JumpTo(64f);
                    _turn[cell].Target = 0f;
                    Passed?.Invoke(still);
                }
            }

            if (still == _turning.Length)
            {
                _isWaving = false;
                WaveDone?.Invoke();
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
            flap.localPosition = (axle * Shelf.Voxel) - new Vector3(0f, 0f, _raise[cell].Value + _kick[cell].Value);
            flap.localRotation = Quaternion.Euler(Mathf.Clamp(_turn[cell].Value, -89f, 89f), 0f, 0f);
        }

        internal Mesh MeshOf(Flap? flap, bool isPinned, bool isLocked)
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

        /// <summary>One cell on its way to a new flap.</summary>
        private sealed class Turning
        {
            public Turning(float landing, float hanging, CellView final)
            {
                Landing = landing;
                Hanging = hanging;
                Final = final;
            }

            public float Landing { get; }

            public float Hanging { get; }

            public CellView Final { get; }

            public float Seconds { get; set; }

            public float NextFlap { get; set; }

            public bool HasHung { get; set; }
        }
    }

    /// <summary>Whether the next flap in a cell could finish a Quad, a Through Line, a Clean Sheet or a Crossing.</summary>
    internal static class BigChance
    {
        /// <param name="suits">What lies on the Board so far. Null for cells that still turn.</param>
        public static bool IsAt(int cell, IReadOnlyList<Suit?> suits)
        {
            int row = BoardGrid.RowOf(cell);
            int column = cell % BoardGrid.Columns;
            foreach (Suit suit in new[] { Suit.Paper, Suit.Goods, Suit.Body, Suit.Word, Suit.Coin })
            {
                int beside = 0;
                for (int c = column - 1; c >= 0 && suits[BoardGrid.CellAt(row, c)] == suit; c--)
                {
                    beside++;
                }

                for (int c = column + 1; c < BoardGrid.Columns && suits[BoardGrid.CellAt(row, c)] == suit; c++)
                {
                    beside++;
                }

                if (beside >= 3 || CouldCross(cell, suit, suits))
                {
                    return true;
                }
            }

            var others = Enumerable.Range(0, BoardGrid.Columns).Where(c => c != column).Select(c => suits[BoardGrid.CellAt(row, c)]).ToList();
            return others.All(s => s != null && s != Suit.Soot) && others.Distinct().Count() == others.Count;
        }

        private static bool CouldCross(int cell, Suit suit, IReadOnlyList<Suit?> suits)
        {
            for (int middle = BoardGrid.CellAt(1, 1); middle <= BoardGrid.CellAt(1, BoardGrid.Columns - 2); middle++)
            {
                var plus = new[] { middle, middle - 1, middle + 1, middle - BoardGrid.Columns, middle + BoardGrid.Columns };
                if (plus.Contains(cell) && plus.All(c => c == cell || suits[c] == suit))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
