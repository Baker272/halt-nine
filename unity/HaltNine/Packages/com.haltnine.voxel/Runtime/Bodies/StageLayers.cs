#nullable enable
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>The layers that say what bumps into what. LookAssets writes them into the project.</summary>
    public static class StageLayers
    {
        public const int First = 8;

        /// <summary>Named in the project settings from <see cref="First"/> on.</summary>
        public static readonly string[] Names = { "Desk", "Bag", "Item", "Paper", "Offcut", "Hand", "Board" };

        public const int Desk = 8;
        public const int Bag = 9;
        public const int Item = 10;
        public const int Paper = 11;
        public const int Offcut = 12;
        public const int Hand = 13;
        public const int Board = 14;

        /// <summary>On the lightest preset, cut pieces land on the desk and the bag and ignore everything else.</summary>
        public static void SetOffcutsSimple(bool simple)
        {
            Physics.IgnoreLayerCollision(Offcut, Offcut, simple);
            Physics.IgnoreLayerCollision(Offcut, Item, simple);
            Physics.IgnoreLayerCollision(Offcut, Hand, simple);
            Physics.IgnoreLayerCollision(Offcut, Board, simple);

            // Papers move without the physics engine.
            Physics.IgnoreLayerCollision(Offcut, Paper, true);
        }
    }
}
