#nullable enable
using System;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Rules;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>What the panels may use. Every tap ends in <see cref="Do"/> or <see cref="Change"/>.</summary>
    internal interface IDesk
    {
        Observation Now { get; }

        ViewState View { get; }

        Words Words { get; }

        GameRules Rules { get; }

        /// <summary>Sends a command to the rules, saves and shows what became of it.</summary>
        void Do(Command command);

        /// <summary>False for a moment after a stamp was picked up.</summary>
        bool IsStampSteady { get; }

        /// <summary>Changes only what the player has open or in hand.</summary>
        void Change(Action<ViewState> change);

        /// <summary>Looks through one slice of the plate, or all of them for -1. The panels stay as they are.</summary>
        void LookThrough(int slice);

        /// <summary>Shows a short text for a moment.</summary>
        void Explain(string text);

        void StartAgain();

        /// <summary>The photograph of the passenger with this hat and this scar.</summary>
        Texture2D Photograph(string hat, string scar);
    }
}
