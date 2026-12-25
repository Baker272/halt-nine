#nullable enable
using System.Linq;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using HaltNine.Voxel;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// After the stamp the forbidden thing itself lies in the lamplight, whether anybody found it or not.
    /// It is the real model, and it only ever comes from a case that is closed.
    /// </summary>
    internal sealed class FindOnDesk : MonoBehaviour
    {
        private const float LiftedFrom = 0.16f;
        private const float DegreesPerSecond = 22f;

        private readonly Spring _height = new Spring(1.8f, 0.45f, 0.0005f);
        private Shelf _shelf = null!;
        private VoxelProp? _thing;
        private int _person;
        private float _turn;

        public static FindOnDesk Create(Shelf shelf, Transform parent, Vector3 place)
        {
            var holder = new GameObject("Find");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = place;
            var find = holder.AddComponent<FindOnDesk>();
            find._shelf = shelf;
            return find;
        }

        public bool IsShown => _thing != null;

        /// <param name="closed">The case whose card is open, or null to clear the desk.</param>
        public void Show(ClosedCaseView? closed, bool atOnce)
        {
            TellPlace? place = closed?.Places.FirstOrDefault(p => p.Tell.Kind == TellKind.ForbiddenGoods && p.Item != null);
            int person = place == null ? 0 : closed!.Result.PersonId;
            if (person != _person)
            {
                _person = person;
                if (_thing != null)
                {
                    Destroy(_thing.gameObject);
                    _thing = null;
                }

                if (place != null)
                {
                    var model = _shelf.Content.Rules.World.GoodsById(place.Item!.Fact.Value.Text).Model;
                    _thing = _shelf.Put(
                        "Find", model.Volume, model.VoxelMillimetres, new Vector3(model.Volume.SizeX / 2f, 0f, model.Volume.SizeZ / 2f), transform, Vector3.zero);
                    _turn = -24f;
                    _height.JumpTo(Options.ReducedMotion ? 0f : LiftedFrom);
                    _height.Target = 0f;
                }
            }

            if (atOnce)
            {
                _height.Finish();
            }

            Pose();
        }

        /// <summary>Puts it down on the mat at once.</summary>
        public void Finish()
        {
            _height.Finish();
            Pose();
        }

        private void Update()
        {
            if (_thing == null)
            {
                return;
            }

            _height.Tick(Time.deltaTime);
            _height.StopAt(0f, isUpper: false, bounce: 0.3f);
            _turn += Options.ReducedMotion ? 0f : DegreesPerSecond * Time.deltaTime;
            Pose();
        }

        private void Pose()
        {
            if (_thing != null)
            {
                _thing.transform.localPosition = new Vector3(0f, _height.Value, 0f);
                _thing.transform.localRotation = Quaternion.Euler(0f, _turn, 0f);
            }
        }
    }
}
