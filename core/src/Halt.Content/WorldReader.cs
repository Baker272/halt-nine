#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Content
{
    /// <summary>Reads the files in content/world.</summary>
    internal sealed class WorldReader
    {
        public const string Folder = "world/";
        public const string RegionsPath = Folder + "regions.json";
        public const string PlacesPath = Folder + "places.json";
        public const string PurposesPath = Folder + "purposes.json";
        public const string PeoplePath = Folder + "people.json";
        public const string GoodsPath = Folder + "goods.json";

        public const string ThemesPath = Folder + "themes.json";

        public static readonly string[] Paths = { RegionsPath, PlacesPath, PurposesPath, PeoplePath, GoodsPath, ThemesPath };

        private readonly HashSet<string> _ids = new HashSet<string>();
        private readonly List<Region> _regions = new List<Region>();
        private readonly List<Place> _places = new List<Place>();
        private readonly List<Purpose> _purposes = new List<Purpose>();
        private readonly List<(ObjectReader Entry, Term Term, string ModelId)> _goods = new List<(ObjectReader, Term, string)>();
        private readonly List<(ObjectReader Entry, DayTheme Theme)> _themes = new List<(ObjectReader, DayTheme)>();
        private PeopleDefinition? _people;
        private ObjectReader? _peopleReader;

        public void Read(string path, ObjectReader reader)
        {
            switch (path)
            {
                case RegionsPath:
                    foreach (ObjectReader entry in reader.Objects("regions"))
                    {
                        _regions.Add(new Region(
                            ReadTerm(entry, "region."),
                            ReadWholeTerm(entry.Object("seal_shape"), "shape."),
                            entry.Number("closed_weekday", 0, Calendar.DaysPerWeek - 1),
                            entry.Number("serial_multiple", 2, 9),
                            entry.Number("grace_days", 0, 15)));
                        entry.Finish();
                    }

                    ReportIfOnlyOne(reader, _regions.Count, "regions");

                    break;
                case PlacesPath:
                    foreach (ObjectReader entry in reader.Objects("places"))
                    {
                        _places.Add(new Place(
                            ReadTerm(entry, "place."), entry.Boolean("on_line"), ReadWholeTerm(entry.Object("landmark"), "landmark.")));
                        entry.Finish();
                    }

                    if (_places.FindAll(p => p.IsOnLine).Count < 2 || _places.TrueForAll(p => p.IsOnLine))
                    {
                        reader.Report("At least two places must be on the line and at least one must not.");
                    }

                    break;
                case PurposesPath:
                    foreach (ObjectReader entry in reader.Objects("purposes"))
                    {
                        _purposes.Add(new Purpose(ReadTerm(entry, "purpose."), entry.Boolean("work")));
                        entry.Finish();
                    }

                    ReportIfOnlyOne(reader, _purposes.Count, "purposes");

                    break;
                case PeoplePath:
                    ReadPeople(reader);
                    break;
                case GoodsPath:
                    foreach (ObjectReader entry in reader.Objects("goods"))
                    {
                        _goods.Add((entry, ReadTerm(entry, "goods."), entry.Text("model")));
                        entry.Finish();
                    }

                    break;
                case ThemesPath:
                    foreach (ObjectReader entry in reader.Objects("themes"))
                    {
                        _themes.Add((entry, new DayTheme(
                            ReadTerm(entry, "theme."), ReadOdds(entry, "purposes"), ReadOdds(entry, "destinations"), ReadOdds(entry, "belongings"),
                            ReadOdds(entry, "bags"), ReadOdds(entry, "hats"))));
                        entry.Finish();
                    }

                    if (_themes.Count < 2)
                    {
                        reader.Report("There must be at least two themes, or every day would have the same one.");
                    }

                    break;
                default:
                    reader.Report("Nothing loads this file. Check its name.");
                    return;
            }

            reader.Finish();
        }

        /// <summary>Puts the parts together once the models and rigs are known. Null when a part is missing.</summary>
        public WorldDefinition? Build(IReadOnlyList<ModelDefinition> models, IReadOnlyList<RigDefinition> rigs, MaterialTable materials)
        {
            var byId = new Dictionary<string, ModelDefinition>();
            foreach (ModelDefinition model in models)
            {
                byId[model.Id] = model;
            }

            var goods = new List<GoodsDefinition>();
            foreach ((ObjectReader entry, Term term, string modelId) in _goods)
            {
                if (!byId.TryGetValue(modelId, out ModelDefinition? model))
                {
                    entry.Report("There is no model \"" + modelId + "\".");
                }
                else if (model.Spaces.Count > 0)
                {
                    entry.Report("The model \"" + modelId + "\" is a bag.");
                }
                else if (model.Volume.CountSolid() < GoodsDefinition.VoxelsToRecognise)
                {
                    entry.Report("The model \"" + modelId + "\" is too small to be recognised in a bag.");
                }
                else
                {
                    goods.Add(GoodsDefinition.Of(term, model, materials));
                }
            }

            var rigIds = new HashSet<string>();
            foreach (RigDefinition rig in rigs)
            {
                rigIds.Add(rig.Id);
            }

            foreach (string body in _people?.Bodies ?? Array.Empty<string>())
            {
                if (!rigIds.Contains(body))
                {
                    _peopleReader!.Report("There is no rig \"" + body + "\".");
                }
            }

            goods.Sort((a, b) => string.CompareOrdinal(a.Term.Id, b.Term.Id));
            if (_people == null)
            {
                return null;
            }

            CheckThemes(models, goods);
            return new WorldDefinition(_regions, _places, _purposes, _people, goods, _themes.ConvertAll(t => t.Theme));
        }

        private static Odds ReadOdds(ObjectReader reader, string name) =>
            new Odds(reader.OptionalNumbersByName(name, Odds.LowestWeight, Odds.HighestWeight));

        private void CheckThemes(IReadOnlyList<ModelDefinition> models, List<GoodsDefinition> goods)
        {
            foreach ((ObjectReader entry, DayTheme theme) in _themes)
            {
                Check(theme.Purposes, "purpose", id => _purposes.Exists(p => p.Term.Id == id));
                Check(theme.Destinations, "stop on the line", id => _places.Exists(p => p.IsOnLine && p.Term.Id == id));
                Check(theme.Belongings, "harmless thing", id => goods.Exists(g => g.Contraband == ContrabandClass.None && g.Term.Id == id));
                Check(theme.Bags, "bag", id => models.Any(m => m.Spaces.Count > 0 && m.Id == id));
                Check(theme.Hats, "hat", id => _people!.Hats.Any(h => h.Id == id));

                void Check(Odds odds, string what, Func<string, bool> exists)
                {
                    foreach (string id in odds.Listed.Where(id => !exists(id)))
                    {
                        entry.Report("There is no " + what + " \"" + id + "\".");
                    }
                }
            }
        }

        private void ReadPeople(ObjectReader reader)
        {
            IReadOnlyList<string> given = reader.Texts("given_names");
            var family = new List<FamilyName>();
            foreach (ObjectReader entry in reader.Objects("family_names"))
            {
                var name = new FamilyName(entry.Text("name"), entry.Text("slip"));
                if (name.Name == name.Slip)
                {
                    entry.Report("The slip must be spelled differently.");
                }

                family.Add(name);
                entry.Finish();
            }

            NumberRange height = reader.Range("height_cm", 50, 250);
            List<Term> hats = ReadTerms(reader, "hats", "hat.");
            List<Term> scars = ReadTerms(reader, "scars", "scar.");
            _people = new PeopleDefinition(given, family, hats, scars, height.Low, height.High, reader.Texts("bodies"));
            _peopleReader = reader;
        }

        private List<Term> ReadTerms(ObjectReader reader, string list, string prefix)
        {
            var terms = new List<Term>();
            foreach (ObjectReader entry in reader.Objects(list))
            {
                terms.Add(ReadWholeTerm(entry, prefix));
            }

            ReportIfOnlyOne(reader, terms.Count, list);
            return terms;
        }

        private static void ReportIfOnlyOne(ObjectReader reader, int count, string list)
        {
            if (count < 2)
            {
                reader.Report("There must be at least two " + list + ", or nobody could have the wrong one.");
            }
        }

        private Term ReadWholeTerm(ObjectReader entry, string prefix)
        {
            Term term = ReadTerm(entry, prefix);
            entry.Finish();
            return term;
        }

        /// <summary>Reads the id and the name of an entry that has more fields.</summary>
        private Term ReadTerm(ObjectReader entry, string prefix)
        {
            string id = entry.Text("id");
            if (!id.StartsWith(prefix, StringComparison.Ordinal))
            {
                entry.Report("The id must start with \"" + prefix + "\".");
            }

            if (!_ids.Add(id))
            {
                // A second name for the world would throw, so this entry gets a made-up id.
                entry.Report("The id \"" + id + "\" is used twice.");
                id += "#" + _ids.Count;
                _ids.Add(id);
            }

            return new Term(id, entry.Text("name"));
        }
    }
}
