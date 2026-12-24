#nullable enable
namespace Halt.Core.Desk
{
    /// <summary>The names under which seals and other effects can change what something at the desk costs.</summary>
    public static class DeskTool
    {
        public const string Call = "tool.call";
        public const string Scale = "tool.scale";
        public const string Bag = "tool.bag";
        public const string XRay = "tool.xray";
        public const string PryBar = "tool.pry_bar";
        public const string Question = "tool.question";
    }

    /// <summary>What each action at the desk costs in Pressure.</summary>
    public sealed class DeskCosts
    {
        public DeskCosts(int call, int weigh, int openBag, int xRay, int cut, int ask)
        {
            Call = call;
            Weigh = weigh;
            OpenBag = openBag;
            XRay = xRay;
            Cut = cut;
            Ask = ask;
        }

        public int Call { get; }

        public int Weigh { get; }

        public int OpenBag { get; }

        public int XRay { get; }

        public int Cut { get; }

        public int Ask { get; }
    }
}
