#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Rules;
using Halt.Core.Voxels;

namespace Halt.Core.Desk
{
    /// <summary>
    /// How a case really was, for showing it after the stamp. It holds the truth, so nothing but
    /// <see cref="DeskView.ClosedCases"/> may hand one out.
    /// </summary>
    public sealed class ClosedCaseView
    {
        private readonly Lazy<ClosedBagView> _bag;
        private readonly Lazy<IReadOnlyList<TellPlace>> _places;

        internal ClosedCaseView(PersonRecord person, CaseResult result, GameRules rules)
        {
            Result = result;
            Documents = DocumentView.AllOf(person.Documents, CaseFacts.Free(person));
            _bag = new Lazy<ClosedBagView>(() => new ClosedBagView(new BagContents(person.Bag, rules)), isThreadSafe: false);
            _places = new Lazy<IReadOnlyList<TellPlace>>(
                () => result.Tells.Select(tell => TellPlace.Of(tell, Bag)).ToArray(), isThreadSafe: false);
        }

        public CaseResult Result { get; }

        /// <summary>Their papers, also when nobody ever looked at them.</summary>
        public IReadOnlyList<DocumentView> Documents { get; }

        /// <summary>Built when first read, and then kept until the next Dawn.</summary>
        public ClosedBagView Bag => _bag.Value;

        /// <summary>Where each of the tells in <see cref="Result"/> was, in the same order.</summary>
        public IReadOnlyList<TellPlace> Places => _places.Value;
    }

    /// <summary>The bag as it was packed, before any cut.</summary>
    public sealed class ClosedBagView
    {
        internal ClosedBagView(BagContents contents)
        {
            ModelId = contents.Record.ModelId;
            HidingPlaces = contents.Interior.HidingSpaces.Select((space, i) => new HidingPlaceView(space.Name, contents.Interior.HidingRooms[i])).ToArray();
            Items = contents.Record.Items
                .Select((item, i) => new ClosedItemView(CaseFacts.Goods(item, contents.HidingPlaceOf(i)), contents.BoxOf(i)))
                .OrderBy(item => item.Fact.Ref.Index)
                .ToArray();
            Whole = contents.Whole;
            Whole.Freeze();
            Opened = contents.Opened(Whole);
            Opened.Freeze();
        }

        public string ModelId { get; }

        /// <summary>The real voxels of the whole bag. Unlike <see cref="BagView.Closed"/>, nothing is filled in.</summary>
        public VoxelVolume Whole { get; }

        /// <summary>The same without the front. The panels of the hiding places are still in it.</summary>
        public VoxelVolume Opened { get; }

        /// <summary>Every hiding place of this model, empty or not.</summary>
        public IReadOnlyList<HidingPlaceView> HidingPlaces { get; }

        /// <summary>Everything that was in it.</summary>
        public IReadOnlyList<ClosedItemView> Items { get; }
    }

    public sealed class HidingPlaceView
    {
        internal HidingPlaceView(string name, VoxelBox box)
        {
            Name = name;
            Box = box;
        }

        /// <summary>Such as false_bottom. The game's texts have a name for each.</summary>
        public string Name { get; }

        /// <summary>The room inside its panels.</summary>
        public VoxelBox Box { get; }
    }

    public sealed class ClosedItemView
    {
        internal ClosedItemView(Fact fact, VoxelBox box)
        {
            Fact = fact;
            Box = box;
        }

        /// <summary>Which goods it is.</summary>
        public Fact Fact { get; }

        public VoxelBox Box { get; }

        /// <summary>The <see cref="HidingPlaceView.Name"/> it lay in. Empty when opening the bag showed it.</summary>
        public string HidingPlace => Fact.Subject;
    }

    /// <summary>
    /// Where to point for one tell. Goods have an item, and a hiding place if they lay in one. A shadow
    /// has a hiding place. What a paper says has that paper. Words, the scale and papers that were not
    /// there have only the field.
    /// </summary>
    public sealed class TellPlace
    {
        private TellPlace(Tell tell, HidingPlaceView? hidingPlace, ClosedItemView? item, int? document)
        {
            Tell = tell;
            HidingPlace = hidingPlace;
            Item = item;
            Document = document;
        }

        public Tell Tell { get; }

        public FactField Field => Tell.Fact.Ref.Field;

        public HidingPlaceView? HidingPlace { get; }

        public ClosedItemView? Item { get; }

        /// <summary>The place in <see cref="ClosedCaseView.Documents"/> of the paper that is wrong.</summary>
        public int? Document { get; }

        internal static TellPlace Of(Tell tell, ClosedBagView bag)
        {
            Fact wrong = tell.Fact;
            return new TellPlace(
                tell,
                wrong.Ref.Source == FactSource.Plate || wrong.Ref.Source == FactSource.Bag ? bag.HidingPlaces.FirstOrDefault(p => p.Name == wrong.Subject) : null,
                wrong.Ref.Source == FactSource.Bag ? bag.Items.First(i => i.Fact.Ref.Equals(wrong.Ref)) : null,
                wrong.Ref.Source == FactSource.Document ? wrong.Ref.Index : (int?)null);
        }
    }
}
