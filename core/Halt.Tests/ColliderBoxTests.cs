#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core.Randomness;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using Xunit;

namespace Halt.Tests
{
    public class ColliderBoxTests
    {
        [Fact]
        public void A_solid_block_is_one_box_that_fits_exactly()
        {
            // Sides that are not multiples of the cell, away from the corner of the volume.
            var volume = new VoxelVolume(40, 30, 20);
            var block = new VoxelBox(3, 5, 7, 22, 18, 17);
            volume.Fill(block, 1);
            Assert.Equal(new[] { block }, ColliderBoxes.Build(volume));
        }

        [Fact]
        public void An_empty_volume_has_no_boxes() => Assert.Empty(ColliderBoxes.Build(new VoxelVolume(9, 9, 9)));

        [Fact]
        public void An_open_crate_stays_open()
        {
            var crate = new VoxelVolume(64, 40, 48);
            crate.Fill(crate.Bounds, 1);
            var room = new VoxelBox(4, 4, 4, 60, 40, 44);
            crate.Fill(room, VoxelVolume.Air);
            List<VoxelBox> boxes = ColliderBoxes.Build(crate);
            AssertCovers(crate, boxes);
            Assert.All(boxes, box => Assert.True(box.ClippedTo(room).IsEmpty));
        }

        [Fact]
        public void Every_ragged_shape_is_covered_with_few_boxes()
        {
            // From almost empty to almost full, so that both ways of saving boxes are used.
            for (ulong seed = 0; seed < 24; seed++)
            {
                RandomStream random = RandomStream.Create(seed, 1);
                var volume = new VoxelVolume(random.Range(1, 70), random.Range(1, 50), random.Range(1, 60));
                int blocks = random.Range(1, 400);
                for (int i = 0; i < blocks; i++)
                {
                    int x = random.Range(0, volume.SizeX), y = random.Range(0, volume.SizeY), z = random.Range(0, volume.SizeZ);
                    volume.Fill(new VoxelBox(x, y, z, x + random.Range(1, 5), y + random.Range(1, 5), z + random.Range(1, 5)), 1);
                }

                List<VoxelBox> boxes = ColliderBoxes.Build(volume);
                AssertCovers(volume, boxes);
                Assert.Equal(boxes, ColliderBoxes.Build(volume));
            }
        }

        [Fact]
        public void Every_model_is_covered_and_bags_stay_mostly_open_inside()
        {
            IReadOnlyList<ModelDefinition> models =
                ContentLoader.Load(ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content"))).Rules.Models;
            foreach (ModelDefinition model in models)
            {
                List<VoxelBox> boxes = ColliderBoxes.Build(model.Volume);
                VoxelVolume covered = AssertCovers(model.Volume, boxes);
                foreach (ModelSpace space in model.Spaces.Where(space => !space.IsHiding))
                {
                    var all = new VoxelVolume(model.Volume.SizeX, model.Volume.SizeY, model.Volume.SizeZ);
                    all.Fill(space.Box, 1);

                    // The curved neck of the instrument case is the worst at 12 percent.
                    Assert.True(covered.CountSolid(space.Box) * 5 < all.CountSolid(), model.Id + " has no room left in " + space.Name + ".");
                }
            }
        }

        /// <summary>Returns the voxels that the boxes cover.</summary>
        private static VoxelVolume AssertCovers(VoxelVolume volume, List<VoxelBox> boxes)
        {
            Assert.InRange(boxes.Count, 1, ColliderBoxes.MostBoxes);
            var covered = new VoxelVolume(volume.SizeX, volume.SizeY, volume.SizeZ);
            VoxelVolume rest = volume.Clone();
            foreach (VoxelBox box in boxes)
            {
                Assert.False(box.IsEmpty);
                Assert.True(volume.Bounds.Contains(box));
                covered.Fill(box, 1);
                rest.Fill(box, VoxelVolume.Air);
            }

            Assert.Equal(0, rest.CountSolid());
            return covered;
        }
    }
}
