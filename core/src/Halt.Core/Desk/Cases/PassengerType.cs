#nullable enable
namespace Halt.Core.Desk.Cases
{
    /// <summary>Who someone really is. Shown only after the stamp. Stored in saves. Never reuse or renumber one.</summary>
    public enum PassengerType : byte
    {
        Clean = 1,
        PaperFault = 2,
        Smuggler = 3,
        Liar = 4,
    }
}
