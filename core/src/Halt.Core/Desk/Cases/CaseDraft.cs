#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Facts;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>A paper, a face or a statement that can still change.</summary>
    internal sealed class DetailSheet
    {
        private readonly List<Detail> _details = new List<Detail>();

        public IReadOnlyList<Detail> Details => _details;

        /// <summary>Setting a detail that is there replaces it, so the order never tells what was changed.</summary>
        public FactValue this[FactField field]
        {
            get
            {
                int at = _details.FindIndex(d => d.Field == field);
                return at >= 0 ? _details[at].Value : throw new KeyNotFoundException("There is no " + field + " here.");
            }

            set
            {
                int at = _details.FindIndex(d => d.Field == field);
                if (at >= 0)
                {
                    _details[at] = new Detail(field, value);
                }
                else
                {
                    _details.Add(new Detail(field, value));
                }
            }
        }
    }

    /// <summary>
    /// One case while it is being made. It starts as an honest person whose papers, bag and words
    /// follow from the truth. Then something may be planted.
    /// </summary>
    internal sealed class CaseDraft
    {
        // In the order they lie in the stack, which is the same for everyone.
        private readonly SortedDictionary<int, (DocumentKind Kind, DetailSheet Sheet)> _papers = new SortedDictionary<int, (DocumentKind, DetailSheet)>();

        public CaseDraft(PassengerType type, DayTheme theme, string bodyId, string bagModelId)
        {
            Type = type;
            Theme = theme;
            BodyId = bodyId;
            BagModelId = bagModelId;
        }

        public PassengerType Type { get; }

        /// <summary>What the day is like. Whoever makes something up reads it too, so that lies fit in as well as the truth.</summary>
        public DayTheme Theme { get; }

        public string BodyId { get; }

        public DetailSheet Face { get; } = new DetailSheet();

        public DetailSheet Statement { get; } = new DetailSheet();

        public string BagModelId { get; }

        public List<FoldedCloth> Clothes { get; set; } = new List<FoldedCloth>();

        public List<PackedItem> Items { get; set; } = new List<PackedItem>();

        /// <summary>The work order or the letter, whichever they carry.</summary>
        public DocumentKind ReasonPaper { get; set; } = DocumentKind.InvitationLetter;

        /// <summary>
        /// What the generator meant to go wrong. Only tests read it, to check that the detectors find
        /// exactly this. No rule may.
        /// </summary>
        public SortedSet<TellKind> Planted { get; } = new SortedSet<TellKind>();

        public DetailSheet Passport => Paper(DocumentKind.Passport);

        public DetailSheet Paper(DocumentKind kind) => _papers[PlaceOf(kind)].Sheet;

        public bool Has(DocumentKind kind) => _papers.ContainsKey(PlaceOf(kind));

        public DetailSheet AddPaper(DocumentKind kind)
        {
            var sheet = new DetailSheet();
            _papers.Add(PlaceOf(kind), (kind, sheet));
            return sheet;
        }

        public void RemovePaper(DocumentKind kind) => _papers.Remove(PlaceOf(kind));

        public PersonRecord ToRecord(int id)
        {
            var documents = new List<Document>();
            foreach ((DocumentKind kind, DetailSheet sheet) in _papers.Values)
            {
                documents.Add(new Document(kind, sheet.Details));
            }

            return new PersonRecord(id, Type, BodyId, Face.Details, documents, Statement.Details, new BagRecord(BagModelId, Clothes, Items));
        }

        private static int PlaceOf(DocumentKind kind) => (int)kind;
    }
}
