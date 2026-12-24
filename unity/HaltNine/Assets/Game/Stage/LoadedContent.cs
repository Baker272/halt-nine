#nullable enable
using Halt.Content;
using UnityEngine;

namespace HaltNine.Stage
{
    /// <summary>Reads the content that the Editor packed into the build.</summary>
    public static class LoadedContent
    {
        public const string ResourceName = "content";

        public static GameContent Load()
        {
            var pack = Resources.Load<TextAsset>(ResourceName);
            if (pack == null)
            {
                throw new MissingReferenceException("The content pack is missing. In the Editor, run Halt Nine > Pack Content.");
            }

            GameContent content = ContentLoader.Load(ContentPack.Unpack(pack.bytes));
            Resources.UnloadAsset(pack);
            return content;
        }
    }
}
