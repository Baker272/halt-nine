#nullable enable
namespace Halt.Core.Desk.Facts
{
    /// <summary>Which detail of a source a fact is. Stored in saves. Never reuse or renumber one.</summary>
    public enum FactField : byte
    {
        // On papers, and some of them in what people say.
        Name = 1,
        Region = 2,
        SealShape = 3,
        Issued = 4,
        Expires = 5,
        Serial = 6,
        Hat = 7,
        Scar = 8,
        Height = 9,
        Destination = 10,
        StayDays = 11,
        Purpose = 12,
        BoardedAt = 13,

        /// <summary>On the scale, or declared on a waybill.</summary>
        Weight = 14,

        /// <summary>A thing in the bag.</summary>
        Goods = 15,

        /// <summary>How much something in a hiding place darkens the plate. 0 means it is empty.</summary>
        Shadow = 16,

        /// <summary>How a passenger took a question.</summary>
        Reply = 17,

        /// <summary>The sight a passenger names when talking about where they are going.</summary>
        Landmark = 18,

        /// <summary>How many grams more the right end of the bag carries than the left end.</summary>
        SideLean = 19,

        /// <summary>How many grams more the back of the bag carries than the front.</summary>
        DepthLean = 20,

        // Lines of the rulebook.
        Today = 40,
        ClosedOn = 41,
        SerialMultiple = 42,
        Stop = 43,
        WeightAllowance = 44,
        RequiredDocument = 45,
        ForbiddenClassA = 46,
        ForbiddenClassB = 47,
        LeanAllowance = 48,

        /// <summary>How long a region's passports stay good after the date on them.</summary>
        GraceDays = 49,
        HeightAllowance = 50,

        /// <summary>A detail that may differ from the photo.</summary>
        FreeToChange = 51,

        // Which stamp each kind of trouble calls for. The strictest one counts.
        StampForPapers = 52,

        /// <summary>For words that too few papers back. See <see cref="PapersToBackAStory"/>.</summary>
        StampForStory = 53,
        StampForIdentity = 54,

        /// <summary>For anything in a hiding place, and for weight that nobody can explain.</summary>
        StampForHiding = 55,
        StampForClassA = 56,
        StampForClassB = 57,

        /// <summary>
        /// How many papers have to say the same as their owner. With fewer the story is false. While
        /// enough back it, a paper that says something else is at fault.
        /// </summary>
        PapersToBackAStory = 58,

        /// <summary>
        /// One line for each stamp that trouble can call for, the mildest first. When a case calls for
        /// several, the one that comes last here is right.
        /// </summary>
        StampOrder = 59,

        /// <summary>The darkest <see cref="Shadow"/> a hiding place may have.</summary>
        ShadowAllowance = 60,

        // How to count from one date to another. Every month and every year is the same.
        DaysPerMonth = 61,
        MonthsPerYear = 62,
    }
}
