#nullable enable
using Halt.Core.Board;
using Halt.Core.Flow;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>Before the train: today's duty, one seal to take, and time to read the rulebook.</summary>
    internal static class DawnPhase
    {
        public static PhaseContent Build(IDesk desk)
        {
            var content = new PhaseContent { Docked = DeskPhase.RulebookPage(desk) };
            content.Pages.Add(new Page("bulletin", desk.Words.PhaseName(Phase.Dawn), () => Bulletin(desk)));
            content.Controls.Add(Make.Button(desk.Words.OpenPlatform, () => desk.Do(new OpenPlatform()), "main"));
            return content;
        }

        private static VisualElement Bulletin(IDesk desk)
        {
            BoardView board = desk.Now.Board;
            VisualElement sheet = Make.Box("sheet").Holding(
                Make.Text(desk.Words.Dawn(desk.Now.Day), "sheet-title"),
                Make.Text(board.Offer.Count > 0 ? desk.Words.Bulletin(board.Duty) : desk.Words.TakenSeal, "body"));
            for (int i = 0; i < board.Offer.Count; i++)
            {
                int index = i;
                sheet.Add(BoardPhase.SealCard(board.Offer[i], () => desk.Do(new TakeSeal(index))));
            }

            if (board.Offer.Count == 0)
            {
                foreach (SealDefinition seal in board.Rack)
                {
                    sheet.Add(BoardPhase.SealCard(seal, null));
                }
            }

            return sheet;
        }
    }
}
