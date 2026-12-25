#nullable enable
using System.Linq;
using Halt.Content;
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
            content.Pages.Add(new Page("bulletin", desk.Words.Game.NameOf(Phase.Dawn), () => Bulletin(desk)));
            content.Controls.Add(Make.Button(desk.Words.Ui("open_platform"), () => desk.Do(new OpenPlatform()), "main"));
            return content;
        }

        private static VisualElement Bulletin(IDesk desk)
        {
            BoardView board = desk.Now.Board;
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Game.NameOf(Phase.Dawn), "sheet-title", "tab-title"));
            string[] lines = desk.Words.Game.Bulletin(desk.Now).Select(line => line.ToString()).ToArray();
            sheet.Add(Make.Text(lines[0], "body"));

            // The choice of the morning comes before everything else there is to read, so that it fits on a closed phone.
            for (int i = 0; i < board.Offer.Count; i++)
            {
                int index = i;
                sheet.Add(WithPlan(desk, board.Offer[i], BoardPhase.SealCard(board.Offer[i], () => desk.Do(new TakeSeal(index)))));
            }

            foreach (string line in lines.Skip(1))
            {
                sheet.Add(Make.Text(line, "body"));
            }

            if (board.Offer.Count == 0)
            {
                foreach (SealDefinition seal in board.Rack)
                {
                    sheet.Add(WithPlan(desk, seal, BoardPhase.SealCard(seal, null)));
                }
            }

            return sheet;
        }

        /// <summary>Under each seal stands what it changes today, so that a choice at Dawn is a plan for the desk.</summary>
        private static VisualElement WithPlan(IDesk desk, SealDefinition seal, VisualElement card)
        {
            string plan = desk.Words.Game.Today(seal);
            return plan.Length == 0 ? card : card.Holding(Make.Text(plan, "body", "seal-plan"));
        }
    }
}
