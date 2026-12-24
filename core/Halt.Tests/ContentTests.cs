#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Halt.Content;
using Halt.Core.Board;
using Xunit;

namespace Halt.Tests
{
    public class ContentTests
    {
        private const string SealPath = "seals/crooked_frame.json";

        [Fact]
        public void The_real_content_has_no_mistakes()
        {
            GameContent content = ContentLoader.Load(RealFiles());
            Assert.Equal(11, content.Rules.Desk.PressurePerPassenger);
            SealDefinition seal = content.Rules.Seals.Single(s => s.Id == "seal.crooked_frame");
            Assert.IsType<WeightPerPattern>(seal.Effects.Single());
            Assert.Null(seal.Unlock);
        }

        [Theory]
        [InlineData("\"price\": 6", "\"price\": 6.5", ":5: Only whole numbers are allowed")]
        [InlineData("\"price\": 6", "\"price\": 0", ":5: \"price\" must be from 1 to 99")]
        [InlineData("\"price\"", "\"prise\"", "Unknown field \"prise\"")]
        [InlineData("\"price\"", "\"prise\"", "\"price\" is missing")]
        [InlineData("\"slant\"", "\"slope\"", ":8: \"pattern\" must be one of")]
        [InlineData("\"weight_per_pattern\"", "\"weight_per_patern\"", ":8: There is no effect kind")]
        [InlineData("\"weight\": 3", "\"proof\": 3", "Unknown field \"proof\"")]
        [InlineData("\"seal.crooked_frame\"", "\"seal.other\"", "The id must match the file name")]
        [InlineData("\"Crooked Frame\"", "\"\"", ":3: \"name\" is empty")]
        [InlineData("each Slant.", "each \u2014 Slant.", "em dash")]
        [InlineData("\"tested\": true", "\"tested\": true, \"tested\": true", "appears twice")]
        public void Mistakes_are_reported_with_their_place(string from, string to, string expected)
        {
            Dictionary<string, byte[]> files = RealFiles();
            string seal = Encoding.UTF8.GetString(files[SealPath]);
            Assert.Contains(from, seal);
            files[SealPath] = Bytes(seal.Replace(from, to));
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(files));
            Assert.Contains(e.Problems, p => p.StartsWith(SealPath, StringComparison.Ordinal) && p.Contains(expected));
        }

        [Fact]
        public void Every_mistake_is_listed_at_once()
        {
            Dictionary<string, byte[]> files = RealFiles();
            files.Remove("strings/en/interface.json");
            files["rules/desk.json"] = Bytes(Encoding.UTF8.GetString(files["rules/desk.json"]).Replace("coin_value", "coins"));
            files["other/thing.json"] = Bytes("{}");
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(files));
            Assert.Equal(4, e.Problems.Count);
        }

        [Fact]
        public void Clothes_need_materials_that_exist()
        {
            Dictionary<string, byte[]> files = RealFiles();
            files["rules/desk.json"] = Bytes(Encoding.UTF8.GetString(files["rules/desk.json"]).Replace("oilcloth_teal", "oilcloth_tael"));
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(files));
            Assert.Contains("There is no material \"oilcloth_tael\".", Assert.Single(e.Problems));
        }

        [Theory]
        [InlineData("goods.json", "model.boots", "model.boot", "There is no model \"model.boot\"")]
        [InlineData("goods.json", "model.boots", "model.doctor_bag", "is a bag")]
        [InlineData("goods.json", "goods.boots", "goods.loaf", "is used twice")]
        [InlineData("goods.json", "goods.boots", "boots", "must start with \"goods.\"")]
        [InlineData("people.json", "\"Corren\"", "\"Corran\"", "must be spelled differently")]
        [InlineData("people.json", "[150, 198]", "[198, 150]", "must go from low to high")]
        [InlineData("people.json", "\"Ilse\"", "7", "may only hold texts")]
        [InlineData("regions.json", "\"shape.bell\"", "\"shape.key\"", "is used twice")]
        public void Mistakes_in_the_world_are_reported(string file, string from, string to, string expected)
        {
            Dictionary<string, byte[]> files = RealFiles();
            string path = "world/" + file;
            string text = Encoding.UTF8.GetString(files[path]);
            Assert.Contains(from, text);
            files[path] = Bytes(text.Replace(from, to));
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(files));
            Assert.Contains(e.Problems, p => p.StartsWith(path, StringComparison.Ordinal) && p.Contains(expected));
        }

        [Fact]
        public void The_hash_follows_rules_but_not_interface_text()
        {
            Dictionary<string, byte[]> files = RealFiles();
            ulong original = ContentLoader.Load(files).Rules.ContentHash;

            files["strings/en/interface.json"] = Bytes("{ \"a\": \"b\" }");
            Assert.Equal(original, ContentLoader.Load(files).Rules.ContentHash);

            files["rules/desk.json"] = Bytes(Encoding.UTF8.GetString(files["rules/desk.json"]).Replace("11", "12"));
            Assert.NotEqual(original, ContentLoader.Load(files).Rules.ContentHash);
        }

        [Fact]
        public void A_pack_holds_the_same_content()
        {
            Dictionary<string, byte[]> files = RealFiles();
            Assert.Equal(files, ContentPack.Unpack(ContentPack.Pack(files)));
        }

        [Fact]
        public void Text_escapes_are_read() =>
            Assert.Equal("a\"\\\n\u00e9", ContentLoader.Load(new Dictionary<string, byte[]>(RealFiles())
            {
                ["strings/en/interface.json"] = Bytes("{ \"k\": \"a\\\"\\\\\\n\\u00e9\" }"),
            }).Strings["k"]);

        [Theory]
        [InlineData("models/suitcase_oxblood.vox", "models/suitcase_oxblood.vox:1: The file is missing.")]
        [InlineData("models/suitcase_oxblood.json", "models/suitcase_oxblood.json:1: The file is missing.")]
        public void A_model_needs_both_of_its_files(string removed, string expected)
        {
            Dictionary<string, byte[]> files = RealFiles();
            files.Remove(removed);
            Assert.Contains(expected, Assert.Throws<ContentException>(() => ContentLoader.Load(files)).Problems);
        }

        private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

        internal static Dictionary<string, byte[]> RealFiles() =>
            new Dictionary<string, byte[]>(ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content")));
    }
}
