#nullable enable
using System.Linq;
using Halt.Content;
using Halt.Core.Desk;
using HaltNine.Voxel.Rigs;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The passenger behind the window. The body, the hat and the mark on the face are what the facts
    /// say, so checking the face against the passport is always fair.
    /// </summary>
    internal sealed class PersonAtWindow : MonoBehaviour
    {
        private const float StepInFrom = 0.7f;

        // Everyone stands so that their face is at the glass. Tall people still stand a little higher.
        private const float ChinHeight = 0.33f;
        private const float UsualChin = 1.83f;
        private const float HeightKept = 0.12f;

        private readonly Spring _way = new Spring(0.75f, 0.95f, 0.001f);
        private Shelf _shelf = null!;
        private RigView? _rig;
        private int _person;
        private float _middle;
        private float _floor;
        private bool _reduced;
        private RigView? _leaver;
        private Vector3 _leaverPlace;
        private float _leaverSeconds;

        public static PersonAtWindow Create(Shelf shelf, Transform parent, Vector3 place)
        {
            var holder = new GameObject("Passenger");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = place;
            var window = holder.AddComponent<PersonAtWindow>();
            window._shelf = shelf;
            return window;
        }

        public bool ReducedMotion
        {
            set => _reduced = value;
        }

        public void Show(PassengerView? passenger, bool atOnce)
        {
            int id = passenger?.PersonId ?? 0;
            if (id != _person)
            {
                _person = id;
                if (_rig != null)
                {
                    LetGo(_rig, _middle, _floor);
                    _rig = null;
                }

                if (passenger != null)
                {
                    Build(passenger);
                    _way.JumpTo(StepInFrom);
                    _way.Target = 0f;
                }
            }

            if (atOnce)
            {
                Finish();
            }

            Pose(Time.time);
        }

        public void Finish()
        {
            _way.Finish();
            if (_leaver != null)
            {
                Destroy(_leaver.gameObject);
                _leaver = null;
            }

            Pose(Time.time);
        }

        /// <summary>The last passenger walks off to the other side while the next one is still coming.</summary>
        private void LetGo(RigView rig, float middle, float floor)
        {
            if (_leaver != null)
            {
                Destroy(_leaver.gameObject);
            }

            _leaver = rig;
            _leaverPlace = new Vector3(middle + _way.Value, floor, 0.05f);
            _leaverSeconds = 0f;
        }

        /// <summary>True when the ray meets the head.</summary>
        public bool IsFaceAt(Ray ray)
        {
            if (_rig == null)
            {
                return false;
            }

            Bounds head = _rig.Joint("head").GetComponent<MeshRenderer>().bounds;
            return head.IntersectRay(ray);
        }

        private void Update()
        {
            if (_leaver != null)
            {
                _leaverSeconds += Time.deltaTime;
                float way = _leaverSeconds * _leaverSeconds * 0.7f;
                _leaver.transform.localPosition = _leaverPlace + new Vector3(-way, _reduced ? 0f : Mathf.Abs(Mathf.Sin(way * 14f)) * 0.025f, 0f);
                _leaver.Joint("head").TurnTo(new Vector3(0f, Mathf.Min(45f, _leaverSeconds * 120f), 0f));
                if (way > 1.1f)
                {
                    Destroy(_leaver.gameObject);
                    _leaver = null;
                }
            }

            if (_rig != null)
            {
                _way.Tick(Time.deltaTime);
                Pose(Time.time);
            }
        }

        private void Build(PassengerView passenger)
        {
            RigDefinition body = _shelf.Rig(passenger.BodyId);
            _rig = _shelf.PutRig(passenger.BodyId, transform, Vector3.zero);
            Hang(passenger.HatId, "hat.");
            Hang(passenger.ScarId, "scar.");

            RigPart hips = body.Parts[0];
            RigPart torso = body.Parts.Single(p => p.Name == "torso");
            RigPart head = body.Parts.Single(p => p.Name == "head");
            RigPart leg = body.Parts.Single(p => p.Name == "leg_left");
            float metres = hips.Model.VoxelMillimetres / 1000f;
            float chin = (torso.Joint.Y - torso.Pivot.Y + head.Joint.Y - head.Pivot.Y) * metres;
            float standing = chin + ((leg.Pivot.Y - leg.Joint.Y) * metres);
            _middle = -(torso.Joint.X - torso.Pivot.X + head.Joint.X) * metres;
            _floor = ChinHeight + ((standing - UsualChin) * HeightKept) - chin;
        }

        private void Hang(string id, string prefix)
        {
            RigPart? part = _shelf.Rig("rig.face").Parts.FirstOrDefault(p => prefix + p.Name == id);
            if (part != null)
            {
                _rig!.Hang(part, "head");
            }
        }

        private void Pose(float time)
        {
            if (_rig == null)
            {
                return;
            }

            float away = Mathf.Abs(_way.Value);
            float step = _reduced ? 0f : Mathf.Abs(Mathf.Sin(_way.Value * 14f)) * Mathf.Clamp01(away * 5f) * 0.025f;
            _rig.transform.localPosition = new Vector3(_middle + _way.Value, _floor + step, 0f);
            if (_reduced)
            {
                return;
            }

            // Breathing and a slow look around, a little different for everyone.
            float own = time + (_person * 1.7f);
            _rig.Joint("head").TurnTo(new Vector3(
                Mathf.Sin(own * 0.9f) * 2f, (Mathf.Sin(own * 0.43f) * 9f) + (Mathf.Sin(own * 0.17f) * 7f), Mathf.Sin(own * 0.7f) * 1.5f));
            _rig.Joint("torso").TurnTo(new Vector3(Mathf.Sin(own * 1.3f) * 0.8f, 0f, Mathf.Sin(own * 0.6f)));
        }
    }
}
