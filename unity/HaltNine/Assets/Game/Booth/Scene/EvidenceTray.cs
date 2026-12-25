#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>The Evidence the player owns, lying in the tray in rows. A new piece drops in and clicks into its place.</summary>
    internal sealed class EvidenceTray : MonoBehaviour
    {
        private const int Columns = 6;
        private const int Most = Columns * 3;
        private const float Size = 0.4f;
        private const float ColumnStep = 0.071f;
        private const float RowStep = 0.082f;
        private const float DropHeight = 0.22f;

        private readonly List<Piece> _pieces = new List<Piece>();
        private Shelf _shelf = null!;
        private BoardWall _board = null!;
        private bool _hasShown;

        /// <param name="place">The middle of the tray's floor.</param>
        public static EvidenceTray Create(Shelf shelf, BoardWall board, Transform parent, Vector3 place)
        {
            var holder = new GameObject("Evidence");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = place;
            var tray = holder.AddComponent<EvidenceTray>();
            tray._shelf = shelf;
            tray._board = board;
            return tray;
        }

        public void Show(IReadOnlyList<Flap> evidence, BoardView board, bool atOnce)
        {
            var onBoard = new HashSet<int>();
            foreach (CellView cell in board.Cells)
            {
                if (cell.EvidenceIndex is { } index)
                {
                    onBoard.Add(index);
                }
            }

            int count = Mathf.Min(evidence.Count, Most);
            for (int i = 0; i < count; i++)
            {
                bool isNew = i >= _pieces.Count;
                if (isNew)
                {
                    _pieces.Add(Make(i));
                }

                Piece piece = _pieces[i];
                bool wasThere = !isNew && piece.Object.activeSelf;
                piece.Object.SetActive(!onBoard.Contains(i));
                piece.Object.GetComponent<MeshFilter>().sharedMesh = _board.MeshOf(evidence[i], false, false);
                if (!wasThere && _hasShown)
                {
                    piece.Drop.JumpTo(DropHeight + (i * 0.03f));
                    piece.Drop.Target = 0f;
                }

                if (atOnce)
                {
                    piece.Drop.Finish();
                }

                Place(i);
            }

            for (int i = count; i < _pieces.Count; i++)
            {
                _pieces[i].Object.SetActive(false);
            }

            _hasShown = true;
        }

        /// <summary>The desk was hit, and what lies in the tray rattles.</summary>
        /// <param name="strength">From 0 to 1, and up to 2 when the Board overloads.</param>
        public void Jolt(float strength, System.Random random)
        {
            foreach (Piece piece in _pieces)
            {
                piece.Drop.Kick(strength * (0.35f + (0.3f * (float)random.NextDouble())));
            }
        }

        public void Finish()
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                _pieces[i].Drop.Finish();
                Place(i);
            }
        }

        private void Update()
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                if (!_pieces[i].Drop.IsStill)
                {
                    _pieces[i].Drop.Tick(Time.deltaTime);
                    _pieces[i].Drop.StopAt(0f, isUpper: false, bounce: 0.3f);
                    Place(i);
                }
            }
        }

        private Piece Make(int index)
        {
            var flap = new GameObject("Evidence " + index, typeof(MeshFilter), typeof(MeshRenderer));
            flap.transform.SetParent(transform, false);
            flap.transform.localScale = Vector3.one * Size;
            flap.GetComponent<MeshRenderer>().sharedMaterial = _shelf.Look.VoxelMaterial;
            return new Piece(flap);
        }

        private void Place(int index)
        {
            Piece piece = _pieces[index];
            float x = ((index % Columns) - ((Columns - 1) / 2f)) * ColumnStep;
            float z = (1 - (index / Columns)) * RowStep;
            piece.Object.transform.localPosition = new Vector3(x, 0.006f + piece.Drop.Value, z);
            piece.Object.transform.localRotation = Quaternion.Euler(90f - (piece.Drop.Value * 160f), 0f, 0f);
        }

        private sealed class Piece
        {
            public Piece(GameObject shown)
            {
                Object = shown;
            }

            public GameObject Object { get; }

            public Spring Drop { get; } = new Spring(2.4f, 0.8f, 0.0002f);
        }
    }
}
