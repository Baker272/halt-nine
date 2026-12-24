#nullable enable
using System.Collections.Generic;
using Halt.Core.Randomness;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// Everyone in a run has their own name. It follows from the seed and their id alone, so nothing
    /// has to be remembered. Names only come round again when every one was used.
    /// </summary>
    internal sealed class NameList
    {
        private readonly string[] _names;

        public NameList(Rolls rolls, PeopleDefinition people)
        {
            _names = new string[people.GivenNames.Count * people.FamilyNames.Count];
            int next = 0;
            foreach (string given in people.GivenNames)
            {
                foreach (FamilyName family in people.FamilyNames)
                {
                    _names[next++] = given + " " + family.Name;
                }
            }

            rolls.For(RollPurpose.Names, 0, 0).Shuffle(_names);
        }

        /// <param name="personId">Unique in the run, and never below 0.</param>
        public string Of(int personId) => _names[personId % _names.Length];
    }
}
