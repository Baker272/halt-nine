#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk;
using Halt.Core.Desk.Facts;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using HaltNine.Voxel.Bodies;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>Where one paper lies: whole millimetres and 1/1024 turns, so that it comes back exactly.</summary>
    internal readonly struct LyingPaper
    {
        public LyingPaper(int document, int x, int z, int turn, int order)
        {
            Document = document;
            X = x;
            Z = z;
            Turn = turn;
            Order = order;
        }

        public int Document { get; }

        public int X { get; }

        public int Z { get; }

        public int Turn { get; }

        /// <summary>0 lies at the bottom.</summary>
        public int Order { get; }
    }

    /// <summary>
    /// The papers on the desk. They slide with a friction of their own and lie on each other in an
    /// order, without the physics engine, because thin boxes stack badly. Nobody needs them to read the
    /// game: a tap opens the page, and the page is always there.
    /// </summary>
    internal sealed class Papers : MonoBehaviour
    {
        private const int PaperMillimetres = 7;
        private const float Thickness = 0.0016f;
        private const float SlideFriction = 2.6f;
        private const float TurnFriction = 620f;
        private const float HandStiffness = 26f;
        private const float FastestFlick = 1.6f;

        // Papers stay where a finger can reach them in every shot of the desk.
        private static Rect Reach => Places.PaperReach;

        private static Vector2 WindowSill => Places.PaperSill;

        private readonly List<Sheet> _sheets = new List<Sheet>();
        private readonly List<Sheet> _leaving = new List<Sheet>();
        private Shelf _shelf = null!;
        private Sheet? _held;
        private Vector2 _finger;
        private Vector2 _grip;
        private int _person;

        /// <summary>A paper began to slide: how fast, from 0 to 1.</summary>
        public event Action<float>? Slid;

        public bool IsStill => _held == null && _leaving.Count == 0 && _sheets.All(s => s.IsStill);

        public static Papers Create(Shelf shelf, Transform parent)
        {
            var holder = new GameObject("Papers");
            holder.transform.SetParent(parent, false);
            var papers = holder.AddComponent<Papers>();
            papers._shelf = shelf;
            return papers;
        }

        /// <param name="lying">Where they lay before, or null to deal them out fresh.</param>
        public void Show(PassengerView? passenger, IReadOnlyList<LyingPaper>? lying, bool atOnce)
        {
            int id = passenger?.PersonId ?? 0;
            if (id != _person)
            {
                _person = id;
                Leave(atOnce);
                if (passenger != null)
                {
                    Deal(passenger, lying);
                }
            }

            if (atOnce)
            {
                Finish();
            }
        }

        public void Finish()
        {
            foreach (Sheet sheet in _leaving)
            {
                Destroy(sheet.Prop.gameObject);
            }

            _leaving.Clear();
            foreach (Sheet sheet in _sheets)
            {
                // Where friction would have stopped it anyway.
                float speed = sheet.Speed.magnitude;
                sheet.Place = Kept(sheet.Place + (sheet.Speed * (speed / (2f * SlideFriction))));
                sheet.Turn += sheet.Spin * Mathf.Abs(sheet.Spin) / (2f * TurnFriction);
                sheet.Speed = Vector2.zero;
                sheet.Spin = 0f;
            }

            Pose();
        }

        public List<LyingPaper> Save() => _sheets.Select((sheet, order) => new LyingPaper(
            sheet.Document,
            Mathf.RoundToInt(sheet.Place.x * 1000f),
            Mathf.RoundToInt(sheet.Place.y * 1000f),
            Mathf.RoundToInt(sheet.Turn / 360f * 1024f),
            order)).ToList();

        /// <summary>The topmost paper under the ray, as its place in the passenger's documents.</summary>
        public bool TryHit(Ray ray, out int document, out float distance)
        {
            Sheet? sheet = Under(ray);
            new Plane(transform.up, transform.position).Raycast(ray, out distance);
            document = sheet?.Document ?? -1;
            return sheet != null;
        }

        /// <summary>The finger takes hold of the topmost paper. It comes to lie on the others.</summary>
        public bool Grab(Ray ray)
        {
            Sheet? sheet = Under(ray);
            if (sheet == null || !TryDesk(ray, out _finger))
            {
                return false;
            }

            _sheets.Remove(sheet);
            _sheets.Add(sheet);
            _held = sheet;
            _grip = Turned(_finger - sheet.Place, sheet.Turn);
            return true;
        }

        public void Drag(Ray ray)
        {
            if (_held != null && TryDesk(ray, out Vector2 finger))
            {
                _finger = finger;
            }
        }

        public void Release()
        {
            if (_held != null)
            {
                _held.Speed = Vector2.ClampMagnitude(_held.Speed, FastestFlick);
                Slid?.Invoke(_held.Speed.magnitude / FastestFlick);
                _held = null;
            }
        }

        /// <summary>The desk was hit: every paper jumps a little.</summary>
        public void Nudge(float strength, System.Random random)
        {
            foreach (Sheet sheet in _sheets)
            {
                sheet.Speed += new Vector2(Between(random, -0.16f, 0.16f), Between(random, -0.16f, 0.1f)) * strength;
                sheet.Spin += Between(random, -70f, 70f) * strength;
            }
        }

        /// <summary>The place on top of the pile, where a stamp comes down.</summary>
        public Vector3 StampPlace()
        {
            Vector2 place = _sheets.Count > 0 ? _sheets[_sheets.Count - 1].Place : Reach.center;
            return new Vector3(place.x, _sheets.Count * Thickness, place.y);
        }

        /// <summary>Leaves ink on the topmost paper. It goes away with the paper.</summary>
        public void Mark(VoxelVolume ink)
        {
            if (_sheets.Count == 0)
            {
                return;
            }

            Transform paper = _sheets[_sheets.Count - 1].Prop.transform;
            VoxelProp mark = _shelf.Put("Ink", ink, 5, new Vector3(ink.SizeX / 2f, 0f, ink.SizeZ / 2f), paper, new Vector3(0f, 0.0072f, 0f));
            mark.transform.localScale = new Vector3(1f, 0.1f, 1f);
        }

        private void Update()
        {
            if (IsStill)
            {
                return;
            }

            float seconds = Mathf.Min(Time.deltaTime, 0.05f);
            foreach (Sheet sheet in _sheets)
            {
                if (sheet == _held)
                {
                    Follow(sheet, seconds);
                }
                else
                {
                    Slide(sheet, seconds);
                    Vector2 kept = Kept(sheet.Place);
                    if (kept != sheet.Place)
                    {
                        sheet.Speed = Vector2.zero;
                        sheet.Place = kept;
                    }
                }
            }

            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                Sheet sheet = _leaving[i];
                sheet.Speed = Vector2.MoveTowards(sheet.Speed, (WindowSill - sheet.Place).normalized * 1.5f, 9f * seconds);
                sheet.Place += sheet.Speed * seconds;
                if (sheet.Place.y > WindowSill.y - 0.02f)
                {
                    Destroy(sheet.Prop.gameObject);
                    _leaving.RemoveAt(i);
                }
            }

            Pose();
        }

        // The finger pulls at the corner it holds, so the paper turns behind it.
        private void Follow(Sheet sheet, float seconds)
        {
            Vector2 corner = Turned(_grip, -sheet.Turn);
            Vector2 pull = _finger - (sheet.Place + corner);
            Vector2 before = sheet.Place;
            sheet.Place = Kept(sheet.Place + (pull * (1f - Mathf.Exp(-HandStiffness * seconds))));
            float twist = ((corner.x * pull.y) - (corner.y * pull.x)) * -2600f;
            sheet.Turn += Mathf.Clamp(twist * seconds * 60f, -4f, 4f);
            sheet.Speed = Vector2.Lerp(sheet.Speed, (sheet.Place - before) / Mathf.Max(seconds, 0.001f), 0.4f);
            sheet.Spin = 0f;
        }

        private static void Slide(Sheet sheet, float seconds)
        {
            sheet.Place += sheet.Speed * seconds;
            sheet.Turn += sheet.Spin * seconds;
            sheet.Speed = Vector2.MoveTowards(sheet.Speed, Vector2.zero, SlideFriction * seconds);
            sheet.Spin = Mathf.MoveTowards(sheet.Spin, 0f, TurnFriction * seconds);
        }

        private void Deal(PassengerView passenger, IReadOnlyList<LyingPaper>? lying)
        {
            bool isKnown = lying != null && lying.Count == passenger.Documents.Count &&
                lying.All(p => p.Document >= 0 && p.Document < passenger.Documents.Count);
            if (isKnown)
            {
                foreach (LyingPaper paper in lying!.OrderBy(p => p.Order))
                {
                    Add(passenger.Documents[paper.Document], new Vector2(paper.X, paper.Z) / 1000f, paper.Turn / 1024f * 360f);
                }

                Pose();
                return;
            }

            // Pushed through under the window, one after the other, the first paper on top.
            var random = new System.Random(passenger.PersonId);
            for (int i = passenger.Documents.Count - 1; i >= 0; i--)
            {
                float part = passenger.Documents.Count == 1 ? 0.5f : (float)i / (passenger.Documents.Count - 1);
                var target = new Vector2(Mathf.Lerp(Places.PaperFan.xMin, Places.PaperFan.xMax, part), Between(random, Places.PaperFan.yMin, Places.PaperFan.yMax));
                Sheet sheet = Add(passenger.Documents[i], WindowSill, Between(random, -10f, 10f));
                Vector2 way = target - WindowSill;
                sheet.Speed = way.normalized * Mathf.Sqrt(2f * SlideFriction * way.magnitude);
                sheet.Spin = Options.ReducedMotion ? 0f : Between(random, -120f, 120f);
            }

            Slid?.Invoke(0.7f);
            Pose();
        }

        private Sheet Add(DocumentView document, Vector2 place, float turn)
        {
            VoxelVolume drawing = PaperDrawing.Of(document.Kind, _shelf);
            VoxelProp prop = _shelf.Put(
                document.Kind.ToString(), drawing, PaperMillimetres, new Vector3(drawing.SizeX / 2f, 0f, drawing.SizeZ / 2f), transform, Vector3.zero);
            prop.gameObject.layer = StageLayers.Paper;
            var sheet = new Sheet(document.Index, prop, new Vector2(drawing.SizeX, drawing.SizeZ) * PaperMillimetres / 1000f) { Place = place, Turn = turn };
            _sheets.Add(sheet);
            return sheet;
        }

        private void Leave(bool atOnce)
        {
            _held = null;
            if (atOnce)
            {
                foreach (Sheet sheet in _sheets)
                {
                    sheet.Prop.gameObject.SetActive(false);
                    Destroy(sheet.Prop.gameObject);
                }
            }
            else
            {
                _leaving.AddRange(_sheets);
            }

            _sheets.Clear();
        }

        private void Pose()
        {
            for (int i = 0; i < _sheets.Count; i++)
            {
                Lay(_sheets[i], (i * Thickness) + (_sheets[i] == _held ? 0.012f : 0f));
            }

            for (int i = 0; i < _leaving.Count; i++)
            {
                Lay(_leaving[i], 0.01f + (i * Thickness));
            }
        }

        private static void Lay(Sheet sheet, float height)
        {
            sheet.Prop.transform.localPosition = new Vector3(sheet.Place.x, height, sheet.Place.y);
            sheet.Prop.transform.localRotation = Quaternion.Euler(0f, sheet.Turn, 0f);

            // A sheet is one voxel thick. Real paper is thinner.
            sheet.Prop.transform.localScale = new Vector3(1f, Thickness * 1000f / PaperMillimetres, 1f);
        }

        private Sheet? Under(Ray ray)
        {
            if (!TryDesk(ray, out Vector2 at))
            {
                return null;
            }

            for (int i = _sheets.Count - 1; i >= 0; i--)
            {
                Vector2 on = Turned(at - _sheets[i].Place, _sheets[i].Turn);
                if (Mathf.Abs(on.x) < _sheets[i].Size.x / 2f && Mathf.Abs(on.y) < _sheets[i].Size.y / 2f)
                {
                    return _sheets[i];
                }
            }

            return null;
        }

        private bool TryDesk(Ray ray, out Vector2 at)
        {
            at = default;
            if (!new Plane(transform.up, transform.position).Raycast(ray, out float distance))
            {
                return false;
            }

            Vector3 place = transform.InverseTransformPoint(ray.GetPoint(distance));
            at = new Vector2(place.x, place.z);
            return true;
        }

        private static Vector2 Kept(Vector2 place) => new Vector2(
            Mathf.Clamp(place.x, Reach.xMin, Reach.xMax), Mathf.Clamp(place.y, Reach.yMin, Reach.yMax));

        // Unity turns clockwise when seen from above.
        private static Vector2 Turned(Vector2 way, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2((way.x * cos) - (way.y * sin), (way.x * sin) + (way.y * cos));
        }

        private static float Between(System.Random random, float low, float high) => low + ((high - low) * (float)random.NextDouble());

        private sealed class Sheet
        {
            public Sheet(int document, VoxelProp prop, Vector2 size)
            {
                Document = document;
                Prop = prop;
                Size = size;
            }

            public int Document { get; }

            public VoxelProp Prop { get; }

            public Vector2 Size { get; }

            public Vector2 Place { get; set; }

            public float Turn { get; set; }

            public Vector2 Speed { get; set; }

            public float Spin { get; set; }

            public bool IsStill => Speed == Vector2.zero && Spin == 0f;
        }
    }

    /// <summary>What each kind of paper looks like from above. The page on the screen has the real words.</summary>
    internal static class PaperDrawing
    {
        public static VoxelVolume Of(DocumentKind kind, Shelf shelf)
        {
            byte paper = shelf.Material(kind == DocumentKind.InvitationLetter ? "blank_stock" : "paper");
            byte ink = shelf.Material("steel");
            switch (kind)
            {
                case DocumentKind.Passport:
                    VoxelVolume book = Sheet(26, 18, shelf.Material("leather_oxblood"));
                    Fill(book, 1, 1, 25, 17, paper);
                    Fill(book, 13, 1, 14, 17, shelf.Material("lining_linen"));
                    Fill(book, 3, 6, 10, 15, shelf.Material("cotton_ochre"));
                    Fill(book, 5, 8, 8, 13, shelf.Material("leather_strap"));
                    Lines(book, 16, 23, 4, 14, ink);
                    return book;
                case DocumentKind.TransitCard:
                    VoxelVolume card = Sheet(22, 13, paper);
                    Fill(card, 0, 9, 22, 13, shelf.Material("painted_wood_blue"));
                    Lines(card, 2, 18, 2, 7, ink);
                    return card;
                case DocumentKind.InvitationLetter:
                    VoxelVolume letter = Sheet(19, 25, paper);
                    Lines(letter, 3, 16, 9, 22, ink);
                    Fill(letter, 12, 3, 16, 7, shelf.Material("enamel_signal_red"));
                    return letter;
                case DocumentKind.FreightWaybill:
                    VoxelVolume bill = Sheet(21, 27, paper);
                    Fill(bill, 2, 21, 19, 25, shelf.Material("cotton_ochre"));
                    Lines(bill, 2, 19, 3, 19, ink);
                    Fill(bill, 13, 3, 14, 19, paper);
                    return bill;
                default:
                    VoxelVolume slip = Sheet(14, 22, paper);
                    Fill(slip, 6, 14, 8, 20, shelf.Material("book_cloth_verdigris"));
                    Fill(slip, 4, 16, 10, 18, shelf.Material("book_cloth_verdigris"));
                    Lines(slip, 2, 12, 3, 12, ink);
                    return slip;
            }
        }

        private static VoxelVolume Sheet(int width, int depth, byte material)
        {
            var sheet = new VoxelVolume(width, 1, depth);
            sheet.Fill(sheet.Bounds, material);
            return sheet;
        }

        private static void Fill(VoxelVolume sheet, int lowX, int lowZ, int highX, int highZ, byte material) =>
            sheet.Fill(new VoxelBox(lowX, 0, lowZ, highX, 1, highZ), material);

        private static void Lines(VoxelVolume sheet, int left, int right, int low, int high, byte ink)
        {
            for (int z = high - 1; z >= low; z -= 3)
            {
                Fill(sheet, left, z, z % 2 == 0 ? right : right - 3, z + 1, ink);
            }
        }
    }
}
