#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    public class BagTests
    {
        private static GameRules Rules => RealContent.Rules;

        private static byte Panel => Rules.Materials.ByKey(Rules.Desk.PanelMaterial).Id;

        public static IEnumerable<object[]> Bags() => RealContent.Rules.Bags.Select(b => new object[] { b.Id });

        /// <summary>Nothing about a bag may tell whether a hiding place is in use until someone looks inside.</summary>
        [Theory]
        [MemberData(nameof(Bags))]
        public void Hiding_places_stay_out_of_sight_and_open_rooms_come_into_view(string bagId)
        {
            BagInterior interior = Rules.EmptyBag(bagId);
            Assert.True(interior.HidingRooms.Count >= 2);

            // Fill every room with a lump, so that reaching a room shows.
            VoxelVolume closed = interior.Volume.Clone();
            foreach (VoxelBox room in interior.HidingRooms.Concat(interior.Rooms))
            {
                Assert.False(room.IsEmpty);
                closed.Fill(room, Panel);
            }

            VoxelVolume opened = closed.Clone();
            foreach (VoxelBox room in interior.Rooms)
            {
                opened.Fill(BagInterior.LidOf(room), VoxelVolume.Air);
            }

            var outside = new Exposure(closed);
            var inside = new Exposure(opened);
            Assert.All(interior.Rooms, room => Assert.Equal(0, outside.CountExposed(room)));
            Assert.All(interior.Rooms, room => Assert.True(inside.CountExposed(room) > 0));
            Assert.All(interior.HidingRooms, room => Assert.Equal(0, outside.CountExposed(room)));
            Assert.All(interior.HidingRooms, room => Assert.Equal(0, inside.CountExposed(room)));
        }

        [Fact]
        public void Every_forbidden_thing_can_hide_somewhere_and_every_bag_can_hide_several()
        {
            List<GoodsDefinition> forbidden = Rules.World.Goods.Where(g => g.Contraband != ContrabandClass.None).ToList();
            ILookup<string, string> fits = (
                from bag in Rules.Bags
                from room in Rules.EmptyBag(bag.Id).HidingRooms
                from goods in forbidden
                where Packer.PackHidden(room, goods, RandomStream.Create(1, 1)) != null
                select (bag.Id, goods.Term.Id)).Distinct().ToLookup(p => p.Item1, p => p.Item2);
            Assert.All(forbidden, g => Assert.Contains(fits, bag => bag.Contains(g.Term.Id)));
            Assert.All(Rules.Bags, bag => Assert.True(fits[bag.Id].Count() >= 3, bag.Id));

            IEnumerable<string> useless =
                from bag in Rules.Bags
                let interior = Rules.EmptyBag(bag.Id)
                from place in Enumerable.Range(0, interior.HidingRooms.Count)
                where forbidden.TrueForAll(goods => Packer.PackHidden(interior.HidingRooms[place], goods, RandomStream.Create(1, 1)) == null)
                select bag.Id + " " + interior.HidingSpaces[place].Name;
            Assert.Empty(useless);
        }

        /// <summary>
        /// Every second bag is stuffed until nothing fits any more. The lean only adds up when opening
        /// a bag shows all of it.
        /// </summary>
        [Fact]
        public void Packed_things_never_overlap_and_all_show_from_the_front()
        {
            for (int id = 1; id <= 100; id++)
            {
                BagRecord record = Person(id).Bag;
                if (id % 2 == 0)
                {
                    RandomStream random = RandomStream.Create((ulong)id, 2);
                    var goods = new List<GoodsDefinition>(Rules.World.Goods);
                    random.Shuffle(goods);
                    record = new BagRecord(record.ModelId, record.Clothes, Packer.PackRooms(Rules.EmptyBag(record.ModelId).Rooms, record.Clothes, goods, goods.Count, random));
                }

                var bag = new BagContents(record, Rules);
                Assert.True(record.Items.Count >= 1);
                VoxelVolume opened = bag.Opened(bag.Whole);
                var exposure = new Exposure(opened);
                var front = new SurfaceView(opened, FaceDirection.Toward);
                for (int i = 0; i < record.Items.Count; i++)
                {
                    VoxelBox box = bag.BoxOf(i);
                    VoxelVolume alone = Turns.Turned(Rules.World.GoodsById(record.Items[i].GoodsId).Model.Volume, record.Items[i].Turn);
                    Assert.Equal(alone.CountSolid(), bag.Whole.CountSolid(box));
                    Assert.Contains(Cells(box), at => front.Depth(at.X, at.Y) >= box.LowZ && front.Depth(at.X, at.Y) < box.HighZ);
                    Assert.True(bag.CanRecognise(i, exposure));
                }
            }
        }

        [Fact]
        public void Clothes_weigh_what_their_folds_say_and_things_lie_on_top()
        {
            int heaviest = Rules.Materials.DensityOf(Rules.HeavyCloth);
            for (int id = 1; id <= 100; id++)
            {
                BagRecord record = Person(id).Bag;
                var bag = new BagContents(record, Rules);
                Assert.NotEmpty(record.Clothes);
                foreach (FoldedCloth piece in record.Clothes)
                {
                    long shell = piece.With(0).MomentIn(Rules).Mass;
                    Assert.InRange(shell + piece.Unseen - piece.MomentIn(Rules).Mass, 0, heaviest);
                    Assert.Equal(shell + (long)piece.MostUnseen(Rules), piece.With(piece.MostUnseen(Rules)).MomentIn(Rules).Mass);
                    Assert.All(Enumerable.Range(0, record.Items.Count), item => Assert.True(bag.BoxOf(item).ClippedTo(piece.Box).IsEmpty));
                    Assert.True(piece.FitsInto(bag.Interior, Rules));
                    Assert.False(piece.With(piece.MostUnseen(Rules) + 1).FitsInto(bag.Interior, Rules));
                }
            }
        }

        /// <summary>Neither the grooves nor the missing layer on the floor may show how much is folded inside.</summary>
        [Fact]
        public void An_open_bag_looks_the_same_however_much_is_folded_inside_the_clothes()
        {
            for (int id = 1; id <= 60; id++)
            {
                BagRecord record = Person(id).Bag;
                VoxelVolume none = Seen(piece => 0);
                Assert.Equal(none, Seen(piece => piece.Unseen));
                Assert.Equal(none, Seen(piece => piece.MostUnseen(Rules)));

                VoxelVolume Seen(Func<FoldedCloth, int> unseen) => new BagOnDesk(
                    1, new BagRecord(record.ModelId, record.Clothes.Select(c => c.With(unseen(c))).ToArray(), record.Items), Rules).Seen(true, Array.Empty<BagCut>());
            }
        }

        [Fact]
        public void Warm_clothes_are_rare_and_never_lie_side_by_side()
        {
            byte[][] covers = Enumerable.Range(1, 200).Select(id => Person(id).Bag.Clothes.Select(c => c.Cover).ToArray()).ToArray();
            Assert.All(covers, row => Assert.All(row.Zip(row.Skip(1)), pair => Assert.False(
                pair.First == pair.Second || (Rules.WarmCloths.Contains(pair.First) && Rules.WarmCloths.Contains(pair.Second)))));
            int warm = covers.Sum(row => row.Count(Rules.WarmCloths.Contains));
            Assert.InRange(warm * 100 / covers.Sum(row => row.Length), 8, 25);
        }

        /// <summary>Or a careful smuggler could only be someone with heavy clothes.</summary>
        [Fact]
        public void The_lightest_clothes_can_make_up_for_something_of_each_forbidden_class()
        {
            foreach (IGrouping<ContrabandClass, GoodsDefinition> goods in Rules.World.Goods.Where(g => g.Contraband != ContrabandClass.None).GroupBy(g => g.Contraband))
            {
                Assert.True(goods.Min(g => Scale.Grams(g.Model.Volume, g.Model.VoxelMillimetres, Rules.Materials)) < Rules.Desk.Clothes.UnseenGrams.Low, goods.Key.ToString());
            }
        }

        [Fact]
        public void Turning_keeps_every_voxel_and_never_mirrors()
        {
            // An L with one odd voxel looks different from its mirror image from every side.
            var shape = new VoxelVolume(3, 4, 5);
            shape.Fill(new VoxelBox(0, 0, 0, 3, 1, 1), 1);
            shape.Fill(new VoxelBox(0, 0, 0, 1, 4, 1), 2);
            shape.Fill(new VoxelBox(0, 0, 0, 1, 1, 5), 3);
            for (int turn = 0; turn < Turns.Count; turn++)
            {
                VoxelVolume turned = Turns.Turned(shape, turn);
                Assert.Equal((turned.SizeX, turned.SizeY, turned.SizeZ), Turns.SizeOf(shape, turn));
                Assert.Equal(shape.CountSolid(), turned.CountSolid());

                // The three arms point along the same corner, so their directions give the handedness.
                Assert.Equal(1, Handedness(Arm(turned, 1), Arm(turned, 2), Arm(turned, 3)));
            }
        }

        [Fact]
        public void The_view_of_a_closed_bag_says_nothing_about_its_inside()
        {
            var empty = new BagOnDesk(1, new BagRecord("model.suitcase_oxblood", Array.Empty<FoldedCloth>(), Array.Empty<PackedItem>()), Rules);
            PersonRecord packed = Enumerable.Range(1, 100).Select(Person).First(p => p.Bag.ModelId == "model.suitcase_oxblood");
            var full = new BagOnDesk(2, packed.Bag, Rules);
            Assert.Equal(empty.Seen(false, Array.Empty<BagCut>()), full.Seen(false, Array.Empty<BagCut>()));
            Assert.NotEqual(empty.Seen(true, Array.Empty<BagCut>()), full.Seen(true, Array.Empty<BagCut>()));
        }

        /// <summary>A piece of the front that hangs over the edge of a hiding place would show it when the bag is opened.</summary>
        [Theory]
        [MemberData(nameof(Bags))]
        public void Hiding_places_lie_wholly_in_the_front_or_wholly_out_of_it(string bagId)
        {
            BagInterior interior = Rules.EmptyBag(bagId);
            foreach (VoxelBox lid in interior.Rooms.Select(BagInterior.LidOf))
            {
                Assert.All(interior.HidingRooms, room => Assert.True(room.ClippedTo(lid).IsEmpty || lid.Contains(room)));
            }
        }

        [Fact]
        public void Things_inside_the_box_of_another_thing_are_refused()
        {
            BagRecord bag = Person(1).Bag;
            BagRecord twice = new BagRecord(bag.ModelId, bag.Clothes, bag.Items.Append(bag.Items[0]).ToArray());
            Assert.Throws<InvalidOperationException>(() => new BagContents(twice, Rules));
        }

        /// <summary>
        /// The view draws only the reported box again, so nothing may change outside of it. Asked in any
        /// order, the desk must give the same bag as when it is built from nothing.
        /// </summary>
        [Theory]
        [MemberData(nameof(Bags))]
        public void Cuts_change_the_seen_bag_only_in_the_reported_box(string bagId)
        {
            BagRecord record = Enumerable.Range(1, 100).Select(id => Person(id).Bag).First(b => b.ModelId == bagId);
            var desk = new BagOnDesk(1, record, Rules);
            var cuts = new List<BagCut>();
            int far = 0;
            foreach (FaceDirection face in new[] { FaceDirection.Toward, FaceDirection.Toward, FaceDirection.Left, FaceDirection.Up, FaceDirection.Away, FaceDirection.Away })
            {
                VoxelVolume closed = desk.Closed(cuts, cuts.Count);
                var frame = new FaceFrame(closed, face);
                VoxelVolume[] before = { desk.Seen(false, cuts), desk.Seen(true, cuts) };
                (int u, int v) = (frame.SizeU / 2, frame.SizeV / 2);
                VoxelBox removed = Cutter.Find(closed, Rules.Materials, face, u, v);
                if (removed.IsEmpty)
                {
                    // The desk refuses a cut that meets nothing, so there is none to check.
                    continue;
                }

                cuts.Add(new BagCut(face, u, v, removed));
                foreach (bool open in new[] { false, true })
                {
                    VoxelBox changed = desk.ChangedByNewest(open, cuts);
                    VoxelVolume now = desk.Seen(open, cuts);
                    Assert.Equal(new BagOnDesk(2, record, Rules).Seen(open, cuts), now);
                    Assert.Equal(changed, new BagOnDesk(2, record, Rules).ChangedByNewest(open, cuts));
                    VoxelVolume patched = before[open ? 1 : 0].Clone();
                    for (int z = changed.LowZ; z < changed.HighZ; z++)
                    {
                        for (int y = changed.LowY; y < changed.HighY; y++)
                        {
                            for (int x = changed.LowX; x < changed.HighX; x++)
                            {
                                patched[x, y, z] = now[x, y, z];
                            }
                        }
                    }

                    Assert.Equal(now, patched);
                    far += cuts[cuts.Count - 1].Removed.Contains(changed) ? 0 : 1;
                }
            }

            Assert.True(far > 0, "No cut opened a room.");
            Assert.Equal(new BagOnDesk(2, record, Rules).Closed(cuts, 2), desk.Closed(cuts, 2));
            Assert.Equal(Enumerable.Range(0, cuts.Count).Select(i => new BagOnDesk(2, record, Rules).PiecesOf(cuts, i)), Enumerable.Range(0, cuts.Count).Select(i => desk.PiecesOf(cuts, i)));
            for (int i = 0; i < cuts.Count; i++)
            {
                VoxelBox box = cuts[i].Removed;
                Assert.Equal(desk.Closed(cuts, i).CountSolid(box), desk.PiecesOf(cuts, i).CountSolid());
            }
        }

        private static PersonRecord Person(int id) =>
            CaseBuilder.Build(PassengerType.Clean, new NameList(new Rolls(1), Rules.World.People).Of(id), DayTheme.Ordinary, RulebookWriter.Write(1, new Rolls(1), Rules), RandomStream.Create((ulong)id, 1), Rules).ToRecord(id);

        private static IEnumerable<(int X, int Y)> Cells(VoxelBox box) =>
            Enumerable.Range(box.LowY, box.HighY - box.LowY).SelectMany(y => Enumerable.Range(box.LowX, box.HighX - box.LowX).Select(x => (x, y)));

        /// <summary>The direction in which the arm of this material leaves the shared corner.</summary>
        private static int[] Arm(VoxelVolume volume, byte material)
        {
            var all = (from z in Enumerable.Range(0, volume.SizeZ)
                       from y in Enumerable.Range(0, volume.SizeY)
                       from x in Enumerable.Range(0, volume.SizeX)
                       where volume[x, y, z] != VoxelVolume.Air
                       select (P: new[] { x, y, z }, M: volume[x, y, z])).ToList();

            // The corner is the one voxel that shares two coordinates with every other one.
            int[] corner = all.Select(a => a.P).Single(c => all.All(o => Enumerable.Range(0, 3).Count(i => o.P[i] == c[i]) >= 2));
            int[] end = all.First(a => a.M == material && !a.P.SequenceEqual(corner)).P;
            return Enumerable.Range(0, 3).Select(i => Math.Sign(end[i] - corner[i])).ToArray();
        }

        private static int Handedness(int[] a, int[] b, int[] c) =>
            (a[0] * ((b[1] * c[2]) - (b[2] * c[1]))) - (a[1] * ((b[0] * c[2]) - (b[2] * c[0]))) + (a[2] * ((b[0] * c[1]) - (b[1] * c[0])));
    }
}
