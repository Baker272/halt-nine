#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>One sheet the player can turn to, with its tab.</summary>
    internal sealed class Page
    {
        public Page(string id, string title, Func<VisualElement> build, Texture2D? sign = null)
        {
            Id = id;
            Title = title;
            Build = build;
            Sign = sign;
        }

        public string Id { get; }

        public string Title { get; }

        public Func<VisualElement> Build { get; }

        public Texture2D? Sign { get; }
    }

    /// <summary>What a phase of the day puts on the screen.</summary>
    internal sealed class PhaseContent
    {
        public List<Page> Pages { get; } = new List<Page>();

        /// <summary>The page that has a place of its own on larger screens, and is a tab on the small one.</summary>
        public Page? Docked { get; set; }

        /// <summary>The row of things to do, always in reach of the thumb.</summary>
        public VisualElement Controls { get; } = Make.Box("controls");

        /// <summary>What the player has claimed so far, or null. With big text it moves into the page, where there is room.</summary>
        public VisualElement? Claims { get; set; }

        /// <summary>A strip between the page and the controls, or null.</summary>
        public VisualElement? Strip { get; set; }
    }

    internal static class Pages
    {
        public const string Face = "face";
        public const string Said = "said";
        public const string Scale = "scale";
        public const string Bag = "bag";
        public const string Plate = "plate";
        public const string Rules = "rules";
        public const string Evidence = "evidence";
        public const string Maths = "maths";
        public const string Patterns = "patterns";
        public const string Seals = "seals";
        public const string Results = "results";
        public const string Paper = "paper";

        public static string OfPaper(int index) => Paper + index;
    }
}
