#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Content
{
    /// <summary>
    /// Turns content files into checked game data. Files are passed in by path, relative
    /// to /content and with forward slashes, so this works the same from a folder or from a build.
    /// </summary>
    public static class ContentLoader
    {
        private const string DeskRulesPath = "rules/desk.json";
        private const string BoardRulesPath = "rules/board.json";
        private const string MaterialsPath = "materials/voxels.json";
        private const string StringsFolder = "strings/en/";
        private const string InterfaceTextPath = StringsFolder + "interface.json";
        private const string SealsFolder = "seals/";
        private const string ModelsFolder = "models/";
        private const string RigsFolder = "rigs/";
        private const string ModelIdPrefix = "model.";
        private const string SealIdPrefix = "seal.";
        private const string RigIdPrefix = "rig.";
        private const string JsonEnding = ".json";
        private const string VoxEnding = ".vox";

        /// <exception cref="ContentException">There is at least one mistake.</exception>
        public static GameContent Load(IReadOnlyDictionary<string, byte[]> files)
        {
            var problems = new List<string>();
            var paths = new List<string>(files.Keys);
            paths.Sort(StringComparer.Ordinal);

            DeskRules? desk = null;
            BoardRules? board = null;
            MaterialTable? materials = null;
            var strings = new Dictionary<string, string>();
            var seals = new List<SealDefinition>();
            var models = new List<ModelDefinition>();
            var world = new WorldReader();
            var rigSources = new List<(string Path, JsonValue Root)>();
            foreach (string path in paths)
            {
                if (path.EndsWith(VoxEnding, StringComparison.Ordinal))
                {
                    // Read together with the JSON file of the same name.
                    RequireFile(path.Substring(0, path.Length - VoxEnding.Length) + JsonEnding, files, problems);
                    continue;
                }

                JsonValue? root = Parse(path, Encoding.UTF8.GetString(files[path]), problems);
                if (root == null)
                {
                    continue;
                }

                if (path == DeskRulesPath)
                {
                    desk = DeskRulesReader.Read(new ObjectReader(root, path, problems));
                }
                else if (path == BoardRulesPath)
                {
                    board = BoardRulesReader.Read(new ObjectReader(root, path, problems));
                }
                else if (path == MaterialsPath)
                {
                    materials = MaterialReader.Read(new ObjectReader(root, path, problems));
                }
                else if (path.StartsWith(StringsFolder, StringComparison.Ordinal))
                {
                    ReadStrings(root, path, strings, problems);
                }
                else if (path.StartsWith(WorldReader.Folder, StringComparison.Ordinal))
                {
                    world.Read(path, new ObjectReader(root, path, problems));
                }
                else if (path.StartsWith(SealsFolder, StringComparison.Ordinal))
                {
                    seals.Add(ReadSeal(new ObjectReader(root, path, problems), path));
                }
                else if (path.StartsWith(ModelsFolder, StringComparison.Ordinal))
                {
                    ModelDefinition? model = ModelReader.Read(new ObjectReader(root, path, problems), IdFor(path, ModelsFolder, ModelIdPrefix), path, files);
                    if (model != null)
                    {
                        models.Add(model);
                    }
                }
                else if (path.StartsWith(RigsFolder, StringComparison.Ordinal))
                {
                    rigSources.Add((path, root));
                }
                else
                {
                    problems.Add(path + ":1: Nothing loads this file. Check the folder name.");
                }
            }

            List<RigDefinition> rigs = ReadRigs(rigSources, models, problems);
            RequireFile(DeskRulesPath, files, problems);
            RequireFile(BoardRulesPath, files, problems);
            RequireFile(MaterialsPath, files, problems);
            RequireFile(InterfaceTextPath, files, problems);
            foreach (string path in WorldReader.Paths)
            {
                RequireFile(path, files, problems);
            }

            WorldDefinition? builtWorld = materials == null || problems.Count > 0 ? null : world.Build(models, rigs, materials);
            if (desk != null && materials != null)
            {
                foreach (string key in desk.Clothes.Calm.Concat(desk.Clothes.Warm).Append(desk.Clothes.Light).Append(desk.Clothes.Heavy).Append(desk.PanelMaterial))
                {
                    if (!HasMaterial(materials, key))
                    {
                        problems.Add(DeskRulesPath + ":1: There is no material \"" + key + "\".");
                    }
                }
            }

            if (problems.Count > 0 || desk == null || builtWorld == null || board == null || materials == null)
            {
                throw new ContentException(problems);
            }

            return new GameContent(new GameRules(desk, builtWorld, board, materials, models, seals, HashRules(paths, files)), rigs, strings);
        }

        private static bool HasMaterial(MaterialTable materials, string key)
        {
            try
            {
                materials.ByKey(key);
                return true;
            }
            catch (KeyNotFoundException)
            {
                return false;
            }
        }

        private static JsonValue? Parse(string path, string text, List<string> problems)
        {
            if (text.IndexOf('\u2014') >= 0)
            {
                problems.Add(path + ":1: Contains an em dash.");
            }

            try
            {
                return JsonReader.Parse(text);
            }
            catch (JsonException e)
            {
                problems.Add(path + ":" + e.Line + ": " + e.Message);
                return null;
            }
        }

        private static void RequireFile(string path, IReadOnlyDictionary<string, byte[]> files, List<string> problems)
        {
            if (!files.ContainsKey(path))
            {
                problems.Add(path + ":1: The file is missing.");
            }
        }

        /// <summary>Every file holds one topic, and a key may only be in one of them.</summary>
        private static void ReadStrings(JsonValue root, string path, Dictionary<string, string> strings, List<string> problems)
        {
            var reader = new ObjectReader(root, path, problems);
            foreach (KeyValuePair<string, JsonValue> member in root.Members)
            {
                string text = reader.Text(member.Key);
                if (Template.TryParse(text) == null)
                {
                    problems.Add(path + ":" + member.Value.Line + ": The braces in \"" + member.Key + "\" do not work out.");
                }

                if (!strings.TryAdd(member.Key, text))
                {
                    problems.Add(path + ":" + member.Value.Line + ": Another file has \"" + member.Key + "\" too.");
                }
            }
        }

        private static SealDefinition ReadSeal(ObjectReader reader, string path)
        {
            string id = reader.Text("id");
            string expected = IdFor(path, SealsFolder, SealIdPrefix);
            if (id != expected)
            {
                reader.Report("The id must match the file name: \"" + expected + "\".");
            }

            string name = reader.Text("name");
            string text = reader.Text("text");
            int price = reader.Number("price", 1, 99);
            string rarity = reader.Choice("rarity", "common", "uncommon", "rare");
            var effects = new List<SealEffect>();
            foreach (ObjectReader effect in reader.Objects("effects"))
            {
                if (SealEffectReader.Read(effect) is { } known)
                {
                    effects.Add(known);
                }
            }

            string? unlock = reader.OptionalText("unlock");
            bool tested = reader.Boolean("tested");
            reader.Finish();
            return new SealDefinition(id, name, text, price, rarity, effects, unlock, tested);
        }

        /// <summary>Rigs name models, so they are read when all models are known.</summary>
        private static List<RigDefinition> ReadRigs(
            List<(string Path, JsonValue Root)> sources, List<ModelDefinition> models, List<string> problems)
        {
            var modelsById = new Dictionary<string, ModelDefinition>();
            foreach (ModelDefinition model in models)
            {
                modelsById[model.Id] = model;
            }

            var rigs = new List<RigDefinition>();
            foreach ((string path, JsonValue root) in sources)
            {
                rigs.Add(RigReader.Read(new ObjectReader(root, path, problems), IdFor(path, RigsFolder, RigIdPrefix), modelsById));
            }

            return rigs;
        }

        private static string IdFor(string path, string folder, string prefix) =>
            prefix + path.Substring(folder.Length, path.Length - folder.Length - JsonEnding.Length);

        /// <summary>Covers everything except interface text and rigs, which cannot change a run.</summary>
        private static ulong HashRules(List<string> sortedPaths, IReadOnlyDictionary<string, byte[]> files)
        {
            var writer = new StateWriter();
            foreach (string path in sortedPaths)
            {
                if (path.StartsWith(StringsFolder, StringComparison.Ordinal) || path.StartsWith(RigsFolder, StringComparison.Ordinal))
                {
                    continue;
                }

                writer.WriteString(path);
                writer.WriteBytes(files[path]);
            }

            return Hash64.Of(writer.ToArray());
        }
    }
}
