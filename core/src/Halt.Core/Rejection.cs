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

        /// <summary>The passenger at the desk needs a stamp first.</summary>
        SomeoneIsWaiting,
        NobodyAtTheDesk,
        ToolNotOwned,

        /// <summary>It would show nothing that is not known already.</summary>
        NothingNew,

        /// <summary>There is nothing solid at that place.</summary>
        NothingToCut,

        /// <summary>The player has not found that fact, or it does not exist. The two look the same.</summary>
        UnknownFact,

        /// <summary>The two facts are about different things.</summary>
        NotComparable,
        TooManyCitations,
        NoSuchCitation,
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

        /// <summary>Nothing in the game needs that stamp yet. See <see cref="Desk.DeskView.Stamps"/>.</summary>
        StampNotInUse,
    }
}
