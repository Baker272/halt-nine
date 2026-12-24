#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Content;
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
            SealDefinition seal = content.Seals.Single(s => s.Id == "seal.crooked_frame");
            Assert.Equal("slant", seal.Effects.Single().Pattern);
            Assert.Null(seal.Unlock);
        }

        [Theory]
        [InlineData("\"price\": 6", "\"price\": 6.5", ":5: Only whole numbers are allowed")]
        [InlineData("\"price\": 6", "\"price\": 0", ":5: \"price\" must be from 1 to 99")]
        [InlineData("\"price\"", "\"prise\"", "Unknown field \"prise\"")]
        [InlineData("\"price\"", "\"prise\"", "\"price\" is missing")]
        [InlineData("\"slant\"", "\"slope\"", ":8: \"pattern\" must be one of")]
        [InlineData("\"seal.crooked_frame\"", "\"seal.other\"", "The id must match the file name")]
        [InlineData("\"Crooked Frame\"", "\"\"", ":3: \"name\" is empty")]
        [InlineData("each Slant.", "each \u2014 Slant.", "em dash")]
        [InlineData("\"tested\": true", "\"tested\": true, \"tested\": true", "appears twice")]
        public void Mistakes_are_reported_with_their_place(string from, string to, string expected)
        {
            Dictionary<string, string> files = RealFiles();
            Assert.Contains(from, files[SealPath]);
            files[SealPath] = files[SealPath].Replace(from, to);
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(files));
            Assert.Contains(e.Problems, p => p.StartsWith(SealPath, StringComparison.Ordinal) && p.Contains(expected));
        }

        [Fact]
        public void Every_mistake_is_listed_at_once()
        {
            Dictionary<string, string> files = RealFiles();
            files.Remove("strings/en.json");
            files["rules/desk.json"] = "{ \"pressure_per_passenger\": 11 }";
            files["other/thing.json"] = "{}";
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(files));
            Assert.Equal(4, e.Problems.Count);
        }

        [Fact]
        public void The_hash_follows_rules_but_not_interface_text()
        {
            Dictionary<string, string> files = RealFiles();
            ulong original = ContentLoader.Load(files).Rules.ContentHash;

            files["strings/en.json"] = "{ \"a\": \"b\" }";
            Assert.Equal(original, ContentLoader.Load(files).Rules.ContentHash);

            files["rules/desk.json"] = files["rules/desk.json"].Replace("11", "12");
            Assert.NotEqual(original, ContentLoader.Load(files).Rules.ContentHash);
        }

        [Fact]
        public void A_pack_holds_the_same_content()
        {
            Dictionary<string, string> files = RealFiles();
            Assert.Equal(files, ContentPack.Unpack(ContentPack.Pack(files)));
        }

        [Fact]
        public void Text_escapes_are_read() =>
            Assert.Equal("a\"\\\n\u00e9", ContentLoader.Load(new Dictionary<string, string>(RealFiles())
            {
                ["strings/en.json"] = "{ \"k\": \"a\\\"\\\\\\n\\u00e9\" }",
            }).Strings["k"]);

        private static Dictionary<string, string> RealFiles() =>
            new Dictionary<string, string>(ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content")));
    }
}
