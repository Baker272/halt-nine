#nullable enable
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>Some goods laid down one way, with their weight. Built once, because bags are packed all the time.</summary>
    internal sealed class TurnedGoods
    {
        public TurnedGoods(VoxelVolume volume, MaterialTable materials)
        {
            Volume = volume;
            Moment = Balance.Of(volume, materials);
        }

        public VoxelVolume Volume { get; }

        public MassMoment Moment { get; }

        public static TurnedGoods[] AllTurns(VoxelVolume model, MaterialTable materials)
        {
            var turns = new TurnedGoods[Turns.Count];
            for (int turn = 0; turn < turns.Length; turn++)
            {
                turns[turn] = new TurnedGoods(Turns.Turned(model, turn), materials);
            }

            return turns;
        }
    }
}
