#nullable enable
using Halt.Core.Desk.Facts;

namespace Halt.Core.Desk.Cases
{
    /// <summary>What a claim says is wrong. It follows from where its facts stand, never from what they say.</summary>
    public enum ClaimMeaning
    {
        /// <summary>These facts name no fault, whatever they say. Such a claim is never right.</summary>
        Nothing = 0,
        Expired,
        IssuedOnClosedDay,
        WrongSealShape,
        BadSerial,
        NotOnThisLine,
        MissingDocument,

        /// <summary>The papers show somebody else.</summary>
        WrongPerson,
        PapersDisagree,
        WrongWeight,
        WrongLean,
        SomethingHidden,
        ForbiddenGoods,

        /// <summary>A paper and its owner say different things.</summary>
        OwnerDisagrees,

        /// <summary>No paper backs what they say.</summary>
        WrongStory,
        WrongLandmark,
    }

    /// <summary>
    /// Reads a claim. The player holds a detail against whatever line they think of, so every line about
    /// the same kind of fault will do, also the one about another region, another town or the stamp.
    /// </summary>
    public static class ClaimReader
    {
        public static ClaimMeaning MeaningOf(FactRef first, FactRef? second)
        {
            if (second == null)
            {
                return Alone(first);
            }

            FactRef other = second.Value;
            if (IsLine(first) == IsLine(other) && first.Field == other.Field)
            {
                return IsLine(first) ? ClaimMeaning.Nothing : SameDetail(first, other);
            }

            ClaimMeaning meaning = Against(first, other);
            return meaning != ClaimMeaning.Nothing ? meaning : Against(other, first);
        }

        internal static bool IsLine(FactRef reference) => reference.Source == FactSource.Rulebook;

        private static ClaimMeaning Alone(FactRef fact) => (fact.Source, fact.Field) switch
        {
            (FactSource.Rulebook, FactField.RequiredDocument) => ClaimMeaning.MissingDocument,
            (FactSource.Document, FactField.Destination) => ClaimMeaning.NotOnThisLine,
            (FactSource.Document, FactField.BoardedAt) => ClaimMeaning.NotOnThisLine,
            (FactSource.Answer, FactField.Destination) => ClaimMeaning.NotOnThisLine,
            (FactSource.Answer, FactField.BoardedAt) => ClaimMeaning.NotOnThisLine,
            (FactSource.Plate, FactField.Shadow) => ClaimMeaning.SomethingHidden,
            (FactSource.Bag, FactField.Goods) => ClaimMeaning.ForbiddenGoods,
            _ => ClaimMeaning.Nothing,
        };

        /// <summary>The same detail in two places.</summary>
        private static ClaimMeaning SameDetail(FactRef first, FactRef second)
        {
            if (Either(FactSource.Face))
            {
                return ClaimMeaning.WrongPerson;
            }

            if (Either(FactSource.Scale))
            {
                return first.Field == FactField.Weight ? ClaimMeaning.WrongWeight : ClaimMeaning.WrongLean;
            }

            return !Either(FactSource.Document) ? ClaimMeaning.Nothing
                : first.Source == second.Source ? ClaimMeaning.PapersDisagree : ClaimMeaning.OwnerDisagrees;

            bool Either(FactSource source) => first.Source == source || second.Source == source;
        }

        /// <param name="fact">The detail that is wrong.</param>
        /// <param name="other">What it is held against, mostly a line of the rulebook.</param>
        private static ClaimMeaning Against(FactRef fact, FactRef other)
        {
            FactField field = other.Field;
            bool isLine = IsLine(other);
            bool isAboutRegion = other.Source == FactSource.Document && field == FactField.Region;
            bool isAboutPapers = isAboutRegion || (isLine && field == FactField.StampForPapers);
            switch (fact.Source)
            {
                case FactSource.Rulebook:
                    return Alone(fact) != ClaimMeaning.Nothing && isLine && field == FactField.StampForPapers ? ClaimMeaning.MissingDocument : ClaimMeaning.Nothing;
                case FactSource.Document when fact.Field == FactField.Expires:
                    return When(ClaimMeaning.Expired, isAboutPapers || (isLine &&
                        (field == FactField.Today || field == FactField.GraceDays || field == FactField.DaysPerMonth || field == FactField.MonthsPerYear)));
                case FactSource.Document when fact.Field == FactField.Issued:
                    return When(ClaimMeaning.IssuedOnClosedDay, isAboutPapers || (isLine && field == FactField.ClosedOn));
                case FactSource.Document when fact.Field == FactField.SealShape:
                    return When(ClaimMeaning.WrongSealShape, isAboutPapers || (isLine && field == FactField.SealShape));
                case FactSource.Document when fact.Field == FactField.Serial:
                    return When(ClaimMeaning.BadSerial, isAboutPapers || (isLine && field == FactField.SerialMultiple));
                case FactSource.Document when fact.Field == FactField.Height || fact.Field == FactField.Scar:
                case FactSource.Face when fact.Field == FactField.Height || fact.Field == FactField.Scar:
                    FactField allowance = fact.Field == FactField.Height ? FactField.HeightAllowance : FactField.FreeToChange;
                    return When(ClaimMeaning.WrongPerson, isLine && (field == allowance || field == FactField.StampForIdentity));
                case FactSource.Document when fact.Field == FactField.Weight:
                case FactSource.Scale when fact.Field == FactField.Weight:
                    return When(ClaimMeaning.WrongWeight, isLine && (field == FactField.WeightAllowance || field == FactField.StampForHiding));
                case FactSource.Scale:
                    return When(ClaimMeaning.WrongLean, isLine && (field == FactField.LeanAllowance || field == FactField.StampForHiding));
                case FactSource.Plate:
                    return When(ClaimMeaning.SomethingHidden,
                        other.Source == FactSource.Bag || (isLine && (field == FactField.ShadowAllowance || field == FactField.StampForHiding)));
                case FactSource.Bag:
                    return When(ClaimMeaning.ForbiddenGoods, isLine &&
                        (field == FactField.ForbiddenClassA || field == FactField.ForbiddenClassB || field == FactField.StampForClassA || field == FactField.StampForClassB));
                case FactSource.Answer when fact.Field == FactField.Landmark:
                    return When(ClaimMeaning.WrongLandmark, field == FactField.Destination || (isLine && (field == FactField.Landmark || field == FactField.StampForStory)));
                case FactSource.Document:
                case FactSource.Answer:
                    return AboutTheTrip(fact, field, isLine);
                default:
                    return ClaimMeaning.Nothing;
            }
        }

        private static ClaimMeaning AboutTheTrip(FactRef fact, FactField line, bool isLine)
        {
            if (!isLine)
            {
                return ClaimMeaning.Nothing;
            }

            if (fact.Field == FactField.Destination && line == FactField.Landmark)
            {
                // "There is no such sight where they are going." The sight they named may stand in either line.
                return ClaimMeaning.WrongLandmark;
            }

            if (Alone(fact) == ClaimMeaning.NotOnThisLine && (line == FactField.Stop || line == FactField.StampForPapers))
            {
                return ClaimMeaning.NotOnThisLine;
            }

            return When(ClaimMeaning.WrongStory, fact.Source == FactSource.Answer && fact.Field != FactField.Reply &&
                (line == FactField.PapersToBackAStory || line == FactField.StampForStory));
        }

        private static ClaimMeaning When(ClaimMeaning meaning, bool isMeant) => isMeant ? meaning : ClaimMeaning.Nothing;
    }
}
