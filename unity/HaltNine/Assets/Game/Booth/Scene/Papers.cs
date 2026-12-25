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
        private const int PaperMillimetres = 4;
        private const float Thickness = 0.0016f;

        /// <summary>A finger next to a paper still gets it, when it is not on another one.</summary>
        private const float Beside = 0.03f;
        private const float SlideFriction = 2.6f;
        private const float TurnFriction = 620f;
        private const float HandStiffness = 26f;
        private const float FastestFlick = 1.6f;

        // One paper follows the other out of the hand.
        private const float DealEvery = 0.085f;
        private const float LeaveEvery = 0.05f;

        // A blow below this only makes them tremble where they lie.
        private const float MovesFrom = 0.3f;
        private const float MostTilt = 24f;
        private const float TrembleSpeed = 0.75f;

        // Papers stay where a finger can reach them in every shot of the desk.
        private static Rect Reach => Places.PaperReach;

        private static Vector2 WindowSill => Places.PaperSill;

        private readonly List<Sheet> _sheets = new List<Sheet>();
        private readonly List<Sheet> _leaving = new List<Sheet>();
        private Shelf _shelf = null!;
        private Portrait _portraits = null!;
        private Sheet? _held;
        private Vector2 _finger;
        private Vector2 _grip;
        private int _person;

        /// <summary>A paper began to slide: how fast, from 0 to 1.</summary>
        public event Action<float>? Slid;

        /// <summary>Every paper has found its place. It may still tremble there, which changes nothing.</summary>
        public bool IsStill => _held == null && _leaving.Count == 0 && _sheets.All(s => s.IsStill);

        public static Papers Create(Shelf shelf, Portrait portraits, Transform parent)
        {
            var holder = new GameObject("Papers");
            holder.transform.SetParent(parent, false);
            var papers = holder.AddComponent<Papers>();
            papers._shelf = shelf;
            papers._portraits = portraits;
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
                sheet.Wait = 0f;
                sheet.Hop.Finish();
                sheet.Tremble.Finish();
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
            sheet.Wait = 0f;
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
                float flick = _held.Speed.magnitude / FastestFlick;
                _held.Hop.Kick(0.4f * flick * flick);
                Slid?.Invoke(flick);
                _held = null;
            }
        }

        /// <summary>
        /// The desk was hit. Every paper hops, the upper ones higher, so that none falls through another.
        /// A hard blow also moves them. A train going by does not, or nobody could save a quiet desk.
        /// </summary>
        /// <param name="strength">From 0 to 1, and up to 2 when the Board overloads.</param>
        public void Nudge(float strength, System.Random random)
        {
            float speed = 0.06f + (0.42f * strength);
            for (int i = 0; i < _sheets.Count; i++)
            {
                Sheet sheet = _sheets[i];
                if (sheet == _held || sheet.Wait > 0f)
                {
                    continue;
                }

                if (sheet.Hop.IsStill)
                {
                    sheet.Flutter = Between(random, 0f, 2f * Mathf.PI);
                }

                float share = 0.75f + (0.25f * (i + 1) / _sheets.Count);
                if (strength <= MovesFrom)
                {
                    // A hop this small would be over before anybody sees it. The edges rattle instead.
                    sheet.Tremble.Kick(TrembleSpeed * strength * share);
                }
                else
                {
                    sheet.Hop.Kick(speed * share);
                    sheet.Speed += new Vector2(Between(random, -0.16f, 0.16f), Between(random, -0.16f, 0.1f)) * strength;
                    sheet.Spin += Between(random, -70f, 70f) * strength;
                }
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
            VoxelProp mark = _shelf.Put("Ink", ink, 5, new Vector3(ink.SizeX / 2f, 0f, ink.SizeZ / 2f), paper, new Vector3(0f, 0.0082f, 0f));
            mark.transform.localScale = new Vector3(1f, 0.1f, 1f);
        }

        private void Update()
        {
            if (IsStill && _sheets.All(s => s.Hop.IsStill && s.Tremble.IsStill))
            {
                return;
            }

            float seconds = Mathf.Min(Time.deltaTime, 0.05f);
            foreach (Sheet sheet in _sheets)
            {
                if (sheet.Wait > 0f && sheet != _held)
                {
                    sheet.Wait -= seconds;
                    if (sheet.Wait <= 0f)
                    {
                        // The later ones are softer, so that five papers do not sound like five passengers.
                        Slid?.Invoke(0.4f);
                    }

                    continue;
                }

                sheet.Hop.Tick(seconds);
                sheet.Tremble.Tick(seconds);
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
                if (sheet.Wait > 0f)
                {
                    sheet.Wait -= seconds;
                    continue;
                }

                sheet.Hop.Tick(seconds);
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
                    Add(passenger, passenger.Documents[paper.Document], new Vector2(paper.X, paper.Z) / 1000f, paper.Turn / 1024f * 360f);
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
                Sheet sheet = Add(passenger, passenger.Documents[i], WindowSill, Between(random, -10f, 10f));
                Vector2 way = target - WindowSill;
                sheet.Speed = way.normalized * Mathf.Sqrt(2f * SlideFriction * way.magnitude);
                sheet.Spin = Options.ReducedMotion ? 0f : Between(random, -120f, 120f);
                sheet.Flutter = Between(random, 0f, 2f * Mathf.PI);
                sheet.Hop.Kick(Between(random, 0.35f, 0.6f));

                // The lowest one comes first, and the rest of the pile stays in the hand for a moment.
                // With less motion too, because each one is heard when it comes.
                sheet.Wait = (_sheets.Count - 1) * DealEvery;
            }

            Slid?.Invoke(0.7f);
            Pose();
        }

        private Sheet Add(PassengerView passenger, DocumentView document, Vector2 place, float turn)
        {
            VoxelVolume drawing = PaperDrawing.Of(document, passenger.BodyId, _shelf, _portraits);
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
                // The top one goes first.
                for (int i = _sheets.Count - 1; i >= 0; i--)
                {
                    Sheet sheet = _sheets[i];
                    sheet.Wait = Options.ReducedMotion ? 0f : (_sheets.Count - 1 - i) * LeaveEvery;
                    sheet.Hop.Kick(0.35f);
                }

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
            sheet.Prop.transform.localPosition = new Vector3(sheet.Place.x, height + sheet.Above, sheet.Place.y);
            sheet.Prop.transform.localRotation = Quaternion.Euler(0f, sheet.Turn, 0f) * Tilt(sheet);

            // A sheet is two voxels thick. Real paper is thinner.
            sheet.Prop.transform.localScale = new Vector3(1f, Thickness * 1000f / (2 * PaperMillimetres), 1f);
        }

        /// <summary>
        /// In the air a paper sways from side to side. It never tilts further than its height allows, so no
        /// edge dips into the desk and it always comes down flat.
        /// </summary>
        private static Quaternion Tilt(Sheet sheet)
        {
            float height = sheet.Above;
            if (height <= 0f)
            {
                return Quaternion.identity;
            }

            float sway = sheet.Flutter + (height * 40f);
            float side = Room(height * 0.6f, sheet.Size.x) * Mathf.Sin(sway);
            float front = Room(height * 0.6f, sheet.Size.y) * Mathf.Cos(sway);
            return Quaternion.Euler(front, 0f, side);

            static float Room(float height, float size) => Mathf.Min(MostTilt, Mathf.Asin(Mathf.Clamp01(height / (size / 2f))) * Mathf.Rad2Deg);
        }

        private Sheet? Under(Ray ray)
        {
            if (!TryDesk(ray, out Vector2 at))
            {
                return null;
            }

            Sheet? nearest = null;
            float away = Beside;
            for (int i = _sheets.Count - 1; i >= 0; i--)
            {
                Vector2 on = Turned(at - _sheets[i].Place, _sheets[i].Turn);
                float outside = Mathf.Max(Mathf.Abs(on.x) - (_sheets[i].Size.x / 2f), Mathf.Abs(on.y) - (_sheets[i].Size.y / 2f));
                if (outside < 0f)
                {
                    return _sheets[i];
                }

                if (outside < away)
                {
                    away = outside;
                    nearest = _sheets[i];
                }
            }

            return nearest;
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

            /// <summary>How long it still stays in the hand, in seconds.</summary>
            public float Wait { get; set; }

            /// <summary>How high it is over its place in the pile. The air lets paper down slowly.</summary>
            public Jump Hop { get; } = new Jump(7f, 0.45f, 0f);

            /// <summary>The rattle of a train that goes by. It rests at exactly 0.</summary>
            public Spring Tremble { get; } = new Spring(8f, 0.13f, 0.00002f);

            public float Above => Hop.Height + Mathf.Abs(Tremble.Value);

            /// <summary>To which side it tilts in the air, as an angle.</summary>
            public float Flutter { get; set; }

            public bool IsStill => Speed == Vector2.zero && Spin == 0f;
        }
    }

    /// <summary>What each kind of paper looks like from above. The page on the screen has the real words.</summary>
    internal static class PaperDrawing
    {
        /// <summary>The model stands and is read from the front. Here it lies on its back.</summary>
        public static VoxelVolume Of(DocumentView document, string body, Shelf shelf, Portrait portraits)
        {
            VoxelVolume standing = shelf.Model(ModelOf(document.Kind)).Volume;
            var lying = new VoxelVolume(standing.SizeX, standing.SizeZ, standing.SizeY);
            for (int x = 0; x < standing.SizeX; x++)
            {
                for (int y = 0; y < standing.SizeY; y++)
                {
                    for (int z = 0; z < standing.SizeZ; z++)
                    {
                        lying[x, standing.SizeZ - 1 - z, y] = standing[x, y, z];
                    }
                }
            }

            RectInt field = PhotoOf(document.Kind);
            if (Portrait.FaceIn(document.Facts) is { } face)
            {
                byte[] photo = portraits.Draw(body, face.Hat, face.Scar, field.width, field.height);
                for (int i = 0; i < photo.Length; i++)
                {
                    lying[field.x + (i % field.width), standing.SizeZ - 1, field.y + (i / field.width)] = photo[i];
                }
            }
            else
            {
                Clear(field);
            }

            // The marks at the corners of the seal are for an empty form.
            RectInt seal = SealOn(document.Kind);
            Clear(seal);
            if (document.Facts.FirstOrDefault(fact => fact.Ref.Field == FactField.SealShape) is { } shape)
            {
                // A sign keeps the outermost of its 16 dots free.
                Texture2D sign = Signs.OfSeal(shape.Value.Text);
                byte ink = shelf.Material("leather_oxblood");
                for (int x = 0; x < seal.width; x++)
                {
                    for (int y = 0; y < seal.height; y++)
                    {
                        if (Signs.HasDot(sign, x + 1, y + 1))
                        {
                            lying[seal.x + x, standing.SizeZ - 1, seal.y + y] = ink;
                        }
                    }
                }
            }

            return lying;

            // An empty frame would look like something that is missing. The back of the sheet is plain.
            void Clear(RectInt part)
            {
                for (int x = part.xMin - 1; x <= part.xMax; x++)
                {
                    for (int y = part.yMin - 1; y <= part.yMax; y++)
                    {
                        lying[x, standing.SizeZ - 1, y] = standing[x, y, standing.SizeZ - 1];
                    }
                }
            }
        }

        /// <summary>The field each model leaves for a photograph. The numbers are those of assets-src/haltvox/papers.py.</summary>
        private static RectInt PhotoOf(DocumentKind kind) => kind switch
        {
            DocumentKind.Passport => new RectInt(6, 12, 18, 22),
            DocumentKind.TransitCard => new RectInt(4, 8, 15, 19),
            DocumentKind.WorkOrder => new RectInt(30, 38, 13, 17),
            DocumentKind.InvitationLetter => new RectInt(6, 36, 13, 17),
            DocumentKind.FreightWaybill => new RectInt(58, 22, 11, 14),
            _ => new RectInt(4, 30, 13, 17),
        };

        /// <summary>The same for the seal.</summary>
        private static RectInt SealOn(DocumentKind kind) => kind switch
        {
            DocumentKind.Passport => new RectInt(48, 6, 14, 14),
            DocumentKind.TransitCard => new RectInt(40, 5, 13, 13),
            DocumentKind.WorkOrder => new RectInt(28, 6, 14, 14),
            DocumentKind.InvitationLetter => new RectInt(29, 7, 14, 14),
            DocumentKind.FreightWaybill => new RectInt(56, 4, 14, 14),
            _ => new RectInt(23, 5, 14, 14),
        };

        private static string ModelOf(DocumentKind kind) => kind switch
        {
            DocumentKind.Passport => "booth_paper_passport",
            DocumentKind.TransitCard => "booth_paper_transit_card",
            DocumentKind.WorkOrder => "booth_paper_work_order",
            DocumentKind.InvitationLetter => "booth_paper_invitation_letter",
            DocumentKind.FreightWaybill => "booth_paper_freight_waybill",
            _ => "booth_paper_medical_slip",
        };
    }
}
