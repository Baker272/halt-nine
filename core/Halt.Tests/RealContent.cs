#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Halt.Content;
using Halt.Core.Rules;

namespace Halt.Tests
{
    /// <summary>The rules made from the real /content folder, loaded once.</summary>
    internal static class RealContent
    {
        private static readonly Lazy<GameRules> Loaded = new Lazy<GameRules>(() => ContentLoader.Load(Files()).Rules);

        public static GameRules Rules => Loaded.Value;

        /// <summary>A fresh copy, so that a test can break one.</summary>
        public static Dictionary<string, byte[]> Files() =>
            new Dictionary<string, byte[]>(ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content")));
    }
}
