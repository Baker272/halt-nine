#nullable enable
using System;
using System.Collections.Generic;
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

        public static readonly string[] Paths = { RegionsPath, PlacesPath, PurposesPath, PeoplePath, GoodsPath };

        private readonly HashSet<string> _ids = new HashSet<string>();
        private readonly List<Region> _regions = new List<Region>();
        private readonly List<Place> _places = new List<Place>();
        private readonly List<Purpose> _purposes = new List<Purpose>();
        private readonly List<(ObjectReader Entry, Term Term, string ModelId)> _goods = new List<(ObjectReader, Term, string)>();
        private readonly List<(ObjectReader Entry, string ModelId)> _looks = new List<(ObjectReader, string)>();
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
                else
                {
                    goods.Add(GoodsDefinition.Of(term, model, materials));
                }
            }

            foreach ((ObjectReader entry, string modelId) in _looks)
            {
                if (!byId.ContainsKey(modelId))
                {
                    entry.Report("There is no model \"" + modelId + "\".");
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
            return _people == null ? null : new WorldDefinition(_regions, _places, _purposes, _people, goods);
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
            var modelIds = new Dictionary<string, string>();
            List<Term> hats = ReadLooks("hats", "hat.");
            List<Term> scars = ReadLooks("scars", "scar.");
            IReadOnlyList<string> bodies = reader.Texts("bodies");
            _people = new PeopleDefinition(given, family, hats, scars, height.Low, height.High, bodies, modelIds);
            _peopleReader = reader;

            List<Term> ReadLooks(string list, string prefix)
            {
                var terms = new List<Term>();
                foreach (ObjectReader entry in reader.Objects(list))
                {
                    Term term = ReadTerm(entry, prefix);
                    if (entry.Has("model"))
                    {
                        string modelId = entry.Text("model");
                        modelIds[term.Id] = modelId;
                        _looks.Add((entry, modelId));
                    }

                    terms.Add(term);
                    entry.Finish();
                }

                ReportIfOnlyOne(reader, terms.Count, list);
                return terms;
            }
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
