using System;
using System.Linq;
using NGMemory.Listening;

namespace ButtonListenerTest
{
    internal sealed class DetectionRow
    {
        internal const string Ok = "ok";
        internal const string KnownLimit = "known limit";
        internal const string Unexpected = "UNEXPECTED";
        internal const string NotRun = "not run";

        private readonly int targetClicks;
        private readonly ButtonClick[] auto;
        private readonly ButtonClick[] invoked;
        private readonly ButtonClick[] input;

        internal DetectionRow(int targetClicks, ButtonClick[] auto, ButtonClick[] invoked, ButtonClick[] input)
        {
            this.targetClicks = targetClicks;
            this.auto = auto;
            this.invoked = invoked;
            this.input = input;
        }

        internal string Status(string expected, IntPtr button)
        {
            bool plausible = auto.Concat(invoked).Concat(input).All(click => click.Button == button && (DateTimeOffset.Now - click.Timestamp).Duration() < TimeSpan.FromSeconds(10));

            if (!plausible || Summary() != expected) return Unexpected;

            return auto.Length == targetClicks ? Ok : KnownLimit;
        }

        internal string Summary()
        {
            return targetClicks + "/" + auto.Length + "/" + invoked.Length + "/" + input.Length;
        }

        internal string Describe()
        {
            return "target +" + targetClicks
                + " | Auto " + Text(auto)
                + " | InvokedEvent " + Text(invoked)
                + " | InputHooks " + Text(input);
        }

        private static string Text(ButtonClick[] clicks)
        {
            if (clicks.Length == 0) return "0";

            return clicks.Length + " (" + string.Join(", ", clicks.Select(click => click.Source.ToString())) + ")";
        }
    }
}
