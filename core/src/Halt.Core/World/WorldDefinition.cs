#nullable enable
using System;
using System.Collections.Generic;

namespace Halt.Core.World
{
    /// <summary>The regions, places and people that cases are made of. Comes from content/world and content/goods.</summary>
    public sealed class WorldDefinition
    {
        private readonly Dictionary<string, string> _names = new Dictionary<string, string>();
        private readonly Dictionary<string, GoodsDefinition> _goodsById = new Dictionary<string, GoodsDefinition>();

        public WorldDefinition(
            IReadOnlyList<Region> regions,
            IReadOnlyList<Place> places,
            IReadOnlyList<Purpose> purposes,
            PeopleDefinition people,
            IReadOnlyList<GoodsDefinition> goods,
            IReadOnlyList<DayTheme> themes)
        {
            Regions = regions;
            Places = places;
            Purposes = purposes;
            People = people;
            Goods = goods;
            Themes = themes;
            foreach (Region region in regions)
            {
                AddName(region.Term);
                AddName(region.SealShape);
            }

            foreach (Place place in places)
            {
                AddName(place.Term);
                AddName(place.Landmark);
            }

            foreach (Purpose purpose in purposes)
            {
                AddName(purpose.Term);
            }

            foreach (Term term in people.Hats)
            {
                AddName(term);
            }

            foreach (Term term in people.Scars)
            {
                AddName(term);
            }

            foreach (GoodsDefinition item in goods)
            {
                AddName(item.Term);
                _goodsById.Add(item.Term.Id, item);
            }

            foreach (DayTheme theme in themes)
            {
                AddName(theme.Term);
            }
        }

        public IReadOnlyList<Region> Regions { get; }

        public IReadOnlyList<Place> Places { get; }

        public IReadOnlyList<Purpose> Purposes { get; }

        public PeopleDefinition People { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<GoodsDefinition> Goods { get; }

        /// <summary>What the trains after the first day can be like.</summary>
        public IReadOnlyList<DayTheme> Themes { get; }

        /// <summary>The English name behind any id in a fact.</summary>
        public string NameOf(string id) => _names.TryGetValue(id, out string? name) ? name : throw new KeyNotFoundException("Nothing is called " + id + ".");

        public bool HasGoods(string id) => _goodsById.ContainsKey(id);

        public GoodsDefinition GoodsById(string id) =>
            _goodsById.TryGetValue(id, out GoodsDefinition? goods) ? goods : throw new KeyNotFoundException("No goods are called " + id + ".");

        private void AddName(Term term)
        {
            if (!_names.TryAdd(term.Id, term.Name))
            {
                throw new ArgumentException("The id " + term.Id + " is used twice.");
            }
        }
    }
}
