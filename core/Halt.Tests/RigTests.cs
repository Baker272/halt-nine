#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Halt.Content;
using Xunit;

namespace Halt.Tests
{
    public class RigTests
    {
        private const string RigPath = "rigs/test_lamp.json";

        private const string Lamp = @"{
  ""id"": ""rig.test_lamp"",
  ""parts"": [
    { ""name"": ""arm"", ""model"": ""model.booth_lamp"" },
    { ""name"": ""shade"", ""model"": ""model.booth_lamp_shade"", ""parent"": ""arm"", ""joint"": [2, 60, 11], ""pivot"": [16, 18, 16], ""turns"": { ""z"": [-20, 25] } }
  ]
}";

        [Fact]
        public void A_rig_joins_its_parts()
        {
            RigDefinition rig = Load(Lamp).Rigs.Single(r => r.Id == "rig.test_lamp");
            Assert.Equal(new[] { "arm", "shade" }, rig.Parts.Select(p => p.Name));
            Assert.Equal(-1, rig.Parts[0].Parent);

            RigPart shade = rig.Parts[1];
            Assert.Equal(0, shade.Parent);
            Assert.Equal("model.booth_lamp_shade", shade.Model.Id);
            Assert.Equal((2, 60, 11), (shade.Joint.X, shade.Joint.Y, shade.Joint.Z));
            Assert.Equal((16, 18, 16), (shade.Pivot.X, shade.Pivot.Y, shade.Pivot.Z));
            Assert.Equal((-20, 25), (shade.TurnZ.Lowest, shade.TurnZ.Highest));
            Assert.Equal((0, 0), (shade.TurnX.Lowest, shade.TurnX.Highest));
        }

        [Fact]
        public void Rigs_do_not_count_as_rules() =>
            Assert.Equal(ContentLoader.Load(ContentTests.RealFiles()).Rules.ContentHash, Load(Lamp).Rules.ContentHash);

        [Theory]
        [InlineData("\"rig.test_lamp\"", "\"rig.other\"", "The id must match the file name")]
        [InlineData("\"parent\": \"arm\"", "\"parent\": \"shade\"", ":5: There is no part \"shade\" above this one")]
        [InlineData("\"name\": \"shade\"", "\"name\": \"arm\"", "Two parts are called \"arm\"")]
        [InlineData("model.booth_lamp_shade", "model.nothing", ":5: There is no model \"model.nothing\"")]
        [InlineData("model.booth_lamp\"", "model.nothing\"", ":4: There is no model \"model.nothing\"")]
        [InlineData("[-20, 25]", "[25, -20]", "needs the lowest angle first")]
        [InlineData("\"z\": [", "\"w\": [", "Unknown field \"w\"")]
        [InlineData("[2, 60, 11]", "[2, 60]", "\"joint\" needs exactly 3 numbers")]
        [InlineData("model.booth_lamp\"", "model.booth_lamp\", \"parent\": \"arm\"", "Unknown field \"parent\"")]
        [InlineData("model.booth_lamp_shade", "model.person_test", "the same voxel size")]
        public void Mistakes_are_reported(string from, string to, string expected)
        {
            Assert.Contains(from, Lamp);
            var e = Assert.Throws<ContentException>(() => Load(Lamp.Replace(from, to)));
            Assert.Contains(e.Problems, p => p.StartsWith(RigPath, StringComparison.Ordinal) && p.Contains(expected));
        }

        private static GameContent Load(string rig)
        {
            Dictionary<string, byte[]> files = ContentTests.RealFiles();
            files[RigPath] = Encoding.UTF8.GetBytes(rig);
            if (rig.Contains("model.person_test"))
            {
                files["models/person_test.json"] = Encoding.UTF8.GetBytes("{ \"id\": \"model.person_test\", \"voxel_mm\": 25, \"spaces\": [] }");
                files["models/person_test.vox"] = files["models/booth_lamp_shade.vox"];
            }

            return ContentLoader.Load(files);
        }
    }
}
