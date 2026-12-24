#nullable enable
using System;
using System.IO;
using Halt.Content;
using Halt.Core.Rules;

namespace Halt.Tests
{
    /// <summary>The rules made from the real /content folder, loaded once.</summary>
    internal static class RealContent
    {
        private static readonly Lazy<GameRules> Loaded = new Lazy<GameRules>(
            () => ContentLoader.Load(ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content"))).Rules);

        public static GameRules Rules => Loaded.Value;
    }
}
