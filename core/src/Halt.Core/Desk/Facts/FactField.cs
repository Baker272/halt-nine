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

        // Lines of the rulebook.
        Today = 40,
        ClosedOn = 41,
        SerialMultiple = 42,
        Stop = 43,
        WeightAllowance = 44,
        RequiredDocument = 45,
        ForbiddenClassA = 46,
        ForbiddenClassB = 47,
    }
}
