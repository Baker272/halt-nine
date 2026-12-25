#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Commands;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Voxels;

namespace Halt.Core.Desk
{
    /// <summary>The passenger at the desk, as far as the player knows them.</summary>
    public sealed class PassengerView
    {
        internal PassengerView(PersonRecord person, Knowledge knowledge, int number, BagOnDesk bag, bool mentionsTheme, bool wasCounted)
        {
            PersonId = person.Id;
            Number = number;
            MentionsTheme = mentionsTheme;
            WasCounted = wasCounted;
            BodyId = person.BodyId;
            HatId = person.FaceValue(FactField.Hat);
            ScarId = person.FaceValue(FactField.Scar);
            Facts = CaseFacts.Known(person, knowledge);
            Documents = DocumentView.AllOf(person.Documents, Facts);
            Face = FactsOf(FactSource.Face, 0);
            Statement = FactsOf(FactSource.Answer, 0);
            Bag = new BagView(person.Bag.ModelId, knowledge, bag, FactsFrom(FactSource.Bag));
            Weight = Find(CaseFacts.ScaleWeight);
            Lean = LeanFrom(CaseFacts.Shown(FactField.SideLean), CaseFacts.Shown(FactField.DepthLean));
            ExpectedLean = LeanFrom(CaseFacts.Expected(FactField.SideLean), CaseFacts.Expected(FactField.DepthLean));
            Plate = knowledge.PlateAfterCuts == null
                ? null
                : new PlateView(bag, knowledge.Cuts.GetRange(0, knowledge.PlateAfterCuts.Value), FactsFrom(FactSource.Plate), bag.Interior.HidingRooms);
            var questions = new List<QuestionView>();
            for (int i = 0; i < knowledge.Questions.Count; i++)
            {
                questions.Add(new QuestionView(knowledge.Questions[i], FactsOf(FactSource.Answer, i + 1)[0]));
            }

            Questions = questions;
            Citations = knowledge.Citations.ToArray();
        }

        /// <summary>Unique in the run.</summary>
        public int PersonId { get; }

        /// <summary>1 for the first passenger on this train.</summary>
        public int Number { get; }

        /// <summary>
        /// True for the few who say something about what today's train is like. The seed picks their
        /// seats, whoever sits there. So it means nothing.
        /// </summary>
        public bool MentionsTheme { get; }

        /// <summary>False for the one who got on after the conductor's count. The tally says nothing about them.</summary>
        public bool WasCounted { get; }

        /// <summary>The rig of their body, such as rig.porter.</summary>
        public string BodyId { get; }

        /// <summary>The hat they wear, such as hat.flat_cap, or hat.none. The same as in <see cref="Face"/>.</summary>
        public string HatId { get; }

        /// <summary>The scar on their face, such as scar.chin, or scar.none. The same as in <see cref="Face"/>.</summary>
        public string ScarId { get; }

        /// <summary>Everything known about them. The lists below hold the same facts, sorted by where they are.</summary>
        public IReadOnlyList<Fact> Facts { get; }

        public IReadOnlyList<DocumentView> Documents { get; }

        public IReadOnlyList<Fact> Face { get; }

        /// <summary>What they said on stepping up.</summary>
        public IReadOnlyList<Fact> Statement { get; }

        public BagView Bag { get; }

        /// <summary>Null until the bag was weighed.</summary>
        public Fact? Weight { get; }

        /// <summary>How the bag stands on the scale. Null until it was weighed.</summary>
        public LeanView? Lean { get; }

        /// <summary>
        /// How it should stand, going by the empty bag and the things in it that lie open, each as if
        /// all its weight sat in the middle of its box. Honest bags are off by a little too. Null until
        /// the bag was both weighed and opened.
        /// </summary>
        public LeanView? ExpectedLean { get; }

        /// <summary>Null until a plate was taken.</summary>
        public PlateView? Plate { get; }

        public IReadOnlyList<QuestionView> Questions { get; }

        /// <summary>What the player claims so far, <see cref="Cite.MostForOneCase"/> at most.</summary>
        public IReadOnlyList<Citation> Citations { get; }

        /// <summary>Null when the player does not know it.</summary>
        public Fact? Find(FactRef reference) => FactList.Find(Facts, reference);

        private LeanView? LeanFrom(FactRef side, FactRef depth) =>
            Find(side) is { } x && Find(depth) is { } z ? new LeanView(x, z) : null;

        private List<Fact> FactsFrom(FactSource source)
        {
            var result = new List<Fact>();
            foreach (Fact fact in Facts)
            {
                if (fact.Ref.Source == source)
                {
                    result.Add(fact);
                }
            }

            return result;
        }

        private List<Fact> FactsOf(FactSource source, int index)
        {
            List<Fact> result = FactsFrom(source);
            result.RemoveAll(f => f.Ref.Index != index);
            return result;
        }
    }

    public sealed class LeanView
    {
        internal LeanView(Fact side, Fact depth)
        {
            Side = side;
            Depth = depth;
        }

        /// <summary>How many grams more the right end carries than the left end.</summary>
        public Fact Side { get; }

        /// <summary>How many grams more the back carries than the front.</summary>
        public Fact Depth { get; }
    }

    public sealed class DocumentView
    {
        internal DocumentView(int index, DocumentKind kind, IReadOnlyList<Fact> facts)
        {
            Index = index;
            Kind = kind;
            Facts = facts;
        }

        /// <summary>The index in the references of its facts.</summary>
        public int Index { get; }

        public DocumentKind Kind { get; }

        public IReadOnlyList<Fact> Facts { get; }

        internal static IReadOnlyList<DocumentView> AllOf(IReadOnlyList<Document> documents, IReadOnlyList<Fact> facts) => documents
            .Select((document, i) => new DocumentView(
                i, document.Kind, facts.Where(f => f.Ref.Source == FactSource.Document && f.Ref.Index == i).ToArray()))
            .ToArray();
    }

    /// <summary>
    /// The bag as anyone can see it. The volumes show the true outside and whatever lies open.
    /// Everything out of sight is filled in with one material and says nothing. The volumes are built
    /// when first read, and then kept.
    /// </summary>
    public sealed class BagView
    {
        private readonly BagOnDesk _bag;
        private readonly BagCut[] _cuts;
        private readonly bool _isOpen;

        internal BagView(string modelId, Knowledge knowledge, BagOnDesk bag, IReadOnlyList<Fact> goods)
        {
            ModelId = modelId;
            Front = Array.ConvertAll(bag.Interior.Rooms.ToArray(), BagInterior.LidOf);
            _bag = bag;
            _cuts = knowledge.Cuts.ToArray();
            _isOpen = knowledge.IsBagOpen;
            var items = new List<BagItemView>();
            foreach (Fact fact in goods)
            {
                for (int i = 0; i < bag.Contents.Record.Items.Count; i++)
                {
                    if (bag.Contents.Record.Items[i].FactIndex == fact.Ref.Index)
                    {
                        items.Add(new BagItemView(fact, bag.Contents.BoxOf(i)));
                    }
                }
            }

            Items = items;
        }

        public string ModelId { get; }

        /// <summary>The closed bag with every hole cut so far. It is frozen, and stays the same object until something changes.</summary>
        public VoxelVolume Closed => _bag.Seen(open: false, _cuts);

        /// <summary>The bag without its front. Null until it was opened.</summary>
        public VoxelVolume? Opened => _isOpen ? _bag.Seen(open: true, _cuts) : null;

        /// <summary>
        /// The parts of the closed bag that come off when it is opened. They turn around their lower
        /// edge and end up lying in front of the bag.
        /// </summary>
        public IReadOnlyList<VoxelBox> Front { get; }

        public IReadOnlyList<BagCut> Cuts => _cuts;

        /// <summary>The real voxels each cut took out, in a volume as big as its box. The same order as <see cref="Cuts"/>.</summary>
        public IReadOnlyList<VoxelVolume> Pieces => _cuts.Select((_, cut) => _bag.PiecesOf(_cuts, cut)).ToArray();

        /// <summary>
        /// The box in which <see cref="Closed"/> looks different since the newest cut. A hole into a
        /// room shows the whole room, so this can be far bigger than the cut. Empty when nothing was cut.
        /// </summary>
        public VoxelBox ChangedInClosed => _bag.ChangedByNewest(open: false, _cuts);

        /// <summary>The same for <see cref="Opened"/>. Null until the bag was opened.</summary>
        public VoxelBox? ChangedInOpened => _isOpen ? _bag.ChangedByNewest(open: true, _cuts) : (VoxelBox?)null;

        /// <summary>The empty bag of this model, with the panels of its hiding places. The expected lean starts from this.</summary>
        public MassMoment EmptyBag => _bag.Interior.Moment;

        /// <summary>The things found so far.</summary>
        public IReadOnlyList<BagItemView> Items { get; }

        /// <summary>
        /// The cut that a tap on the bag means, by the voxel that was hit and the side of it. Places are
        /// always places in the closed bag, also on the front when it lies on the desk. A tap on an
        /// inner wall or on something in the bag means the outer wall behind it, at the same place.
        /// </summary>
        public Cut CutAt(int x, int y, int z, FaceDirection side) => Tap.ToCut(Closed, x, y, z, side);
    }

    public sealed class BagItemView
    {
        internal BagItemView(Fact fact, VoxelBox box)
        {
            Fact = fact;
            Box = box;
        }

        /// <summary>Which goods it is.</summary>
        public Fact Fact { get; }

        /// <summary>Where in the bag it lies, so that a tap can find it.</summary>
        public VoxelBox Box { get; }
    }

    public sealed class PlateView
    {
        private readonly BagOnDesk _bag;
        private readonly IReadOnlyList<BagCut> _cuts;

        internal PlateView(BagOnDesk bag, IReadOnlyList<BagCut> cuts, IReadOnlyList<Fact> shadows, IReadOnlyList<VoxelBox> places)
        {
            _bag = bag;
            _cuts = cuts;
            Shadows = shadows;
            Places = places;
        }

        /// <summary>
        /// How many cuts the bag had when the plate was taken. While <see cref="BagView.Cuts"/> has as many,
        /// another plate would show the same and is refused.
        /// </summary>
        public int AfterCuts => _cuts.Count;

        /// <summary>Developed when first read, and then kept.</summary>
        public XRayPlate Image => _bag.Plate(_cuts, _cuts.Count);

        /// <summary>One for each hiding place of the bag, empty or not. Their index is the place in <see cref="Places"/>.</summary>
        public IReadOnlyList<Fact> Shadows { get; }

        /// <summary>Where the hiding places are, so that a tap on the plate can find one.</summary>
        public IReadOnlyList<VoxelBox> Places { get; }
    }

    public sealed class QuestionView
    {
        internal QuestionView(Citation about, Fact answer)
        {
            First = about.First;
            Second = about.Second!.Value;
            Answer = answer;
        }

        public FactRef First { get; }

        public FactRef Second { get; }

        public Fact Answer { get; }
    }
}
