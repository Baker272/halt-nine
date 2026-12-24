#nullable enable
namespace Halt.Core
{
    /// <summary>Why a command was not allowed. A rejected command changes nothing.</summary>
    public enum Rejection
    {
        None = 0,
        NotInThisPhase,
        NoPassengersLeft,
        NotEnoughPressure,
        NotAtThisStage,
        NoSuchEvidence,
        NoSuchCell,
        NoSuchSuit,
        AlreadyPinned,
        NoPinsLeft,
        CellIsTaken,
        CellIsEmpty,
        NoReflipsLeft,
        NothingToFlip,
        NotOnOffer,
        NothingChanges,
    }
}
