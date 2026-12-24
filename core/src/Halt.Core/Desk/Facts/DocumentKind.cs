#nullable enable
namespace Halt.Core.Desk.Facts
{
    /// <summary>Stored in saves. Never reuse or renumber one.</summary>
    public enum DocumentKind : byte
    {
        Passport = 1,
        TransitCard = 2,
        WorkOrder = 3,
        InvitationLetter = 4,
        FreightWaybill = 5,
        MedicalSlip = 6,
    }
}
