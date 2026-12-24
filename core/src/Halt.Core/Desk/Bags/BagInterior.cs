#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// An empty bag with its compartments closed off. Every bag of a model has every compartment,
    /// so finding one means nothing. Only what lies inside does.
    /// </summary>
    internal sealed class BagInterior
    {
        private BagInterior(
            ModelDefinition model, VoxelVolume volume, IReadOnlyList<VoxelBox> rooms, IReadOnlyList<ModelSpace> hidingSpaces, IReadOnlyList<VoxelBox> hidingRooms, MassMoment moment)
        {
            Model = model;
            Volume = volume;
            Rooms = rooms;
            HidingSpaces = hidingSpaces;
            HidingRooms = hidingRooms;
            Moment = moment;
        }

        public ModelDefinition Model { get; }

        /// <summary>Clone it to put something in.</summary>
        public VoxelVolume Volume { get; }

        /// <summary>The free room for belongings, which opening the bag shows. Some bags have more than one.</summary>
        public IReadOnlyList<VoxelBox> Rooms { get; }

        /// <summary>In the order the model lists them.</summary>
        public IReadOnlyList<ModelSpace> HidingSpaces { get; }

        /// <summary>The free room in each hiding space.</summary>
        public IReadOnlyList<VoxelBox> HidingRooms { get; }

        /// <summary>The weight of the empty bag and where it sits.</summary>
        public MassMoment Moment { get; }

        /// <summary>The part in front of a room, which comes off when the bag is opened.</summary>
        public static VoxelBox LidOf(VoxelBox room) => new VoxelBox(room.LowX, room.LowY, 0, room.HighX, room.HighY, room.LowZ);

        /// <summary>True when there is something solid under all of this box.</summary>
        public bool HasFloorUnder(VoxelBox box) =>
            Volume.CountSolid(new VoxelBox(box.LowX, box.LowY - 1, box.LowZ, box.HighX, box.LowY, box.HighZ)) == (box.HighX - box.LowX) * (box.HighZ - box.LowZ);

        public static BagInterior Of(ModelDefinition model, MaterialTable materials, byte panel)
        {
            VoxelVolume volume = model.Volume.Clone();
            var hidingSpaces = new List<ModelSpace>();
            var openSpaces = new List<ModelSpace>();
            foreach (ModelSpace space in model.Spaces)
            {
                if (space.IsHiding)
                {
                    CloseOff(volume, space.Box, hidingSpaces, panel);
                    hidingSpaces.Add(space);
                }
                else
                {
                    openSpaces.Add(space);
                }
            }

            volume.Freeze();
            return new BagInterior(model, volume, FreeRooms(volume, openSpaces), hidingSpaces, FreeRooms(volume, hidingSpaces), Balance.Of(volume, materials));
        }

        private static List<VoxelBox> FreeRooms(VoxelVolume volume, List<ModelSpace> spaces)
        {
            var rooms = new List<VoxelBox>();
            foreach (ModelSpace space in spaces)
            {
                rooms.Add(FreeRoom(volume, space.Box));
            }

            return rooms;
        }

        /// <summary>Builds a wall one voxel thick around a hiding place, but never inside an earlier one.</summary>
        private static void CloseOff(VoxelVolume volume, VoxelBox box, List<ModelSpace> earlier, byte panel)
        {
            for (int z = box.LowZ - 1; z <= box.HighZ; z++)
            {
                for (int y = box.LowY - 1; y <= box.HighY; y++)
                {
                    for (int x = box.LowX - 1; x <= box.HighX; x++)
                    {
                        if (volume.Contains(x, y, z) && volume[x, y, z] == VoxelVolume.Air &&
                            !IsInside(box, x, y, z) && !IsInsideAny(earlier, x, y, z))
                        {
                            volume[x, y, z] = panel;
                        }
                    }
                }
            }
        }

        private static bool IsInsideAny(List<ModelSpace> spaces, int x, int y, int z)
        {
            foreach (ModelSpace space in spaces)
            {
                if (IsInside(space.Box, x, y, z))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsInside(VoxelBox box, int x, int y, int z) =>
            x >= box.LowX && x < box.HighX && y >= box.LowY && y < box.HighY && z >= box.LowZ && z < box.HighZ;

        /// <summary>Takes the fullest side off the box again and again until nothing solid is left in it.</summary>
        private static VoxelBox FreeRoom(VoxelVolume volume, VoxelBox box)
        {
            while (!box.IsEmpty && volume.CountSolid(box) > 0)
            {
                VoxelBox best = default;
                long bestSolid = 0;
                long bestArea = 1;
                foreach ((VoxelBox layer, VoxelBox rest) in Sides(box))
                {
                    long solid = volume.CountSolid(layer);
                    long area = (long)(layer.HighX - layer.LowX) * (layer.HighY - layer.LowY) * (layer.HighZ - layer.LowZ);
                    if (solid * bestArea > bestSolid * area)
                    {
                        best = rest;
                        bestSolid = solid;
                        bestArea = area;
                    }
                }

                if (bestSolid == 0)
                {
                    throw new ArgumentException("Something stands in the middle of a space that must be empty.");
                }

                box = best;
            }

            return box;
        }

        /// <summary>Each outer layer of the box with what is left without it.</summary>
        private static (VoxelBox Layer, VoxelBox Remainder)[] Sides(VoxelBox b)
        {
            VoxelBox X(int low, int high) => new VoxelBox(low, b.LowY, b.LowZ, high, b.HighY, b.HighZ);
            VoxelBox Y(int low, int high) => new VoxelBox(b.LowX, low, b.LowZ, b.HighX, high, b.HighZ);
            VoxelBox Z(int low, int high) => new VoxelBox(b.LowX, b.LowY, low, b.HighX, b.HighY, high);
            return new[]
            {
                (X(b.LowX, b.LowX + 1), X(b.LowX + 1, b.HighX)),
                (X(b.HighX - 1, b.HighX), X(b.LowX, b.HighX - 1)),
                (Y(b.LowY, b.LowY + 1), Y(b.LowY + 1, b.HighY)),
                (Y(b.HighY - 1, b.HighY), Y(b.LowY, b.HighY - 1)),
                (Z(b.LowZ, b.LowZ + 1), Z(b.LowZ + 1, b.HighZ)),
                (Z(b.HighZ - 1, b.HighZ), Z(b.LowZ, b.HighZ - 1)),
            };
        }
    }
}
