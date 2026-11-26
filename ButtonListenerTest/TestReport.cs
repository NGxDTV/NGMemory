using System;

namespace ButtonListenerTest
{
    internal sealed class TestReport
    {
        internal int Failures { get; private set; }

        internal int Skipped { get; private set; }

        internal void Section(string title)
        {
            Console.WriteLine();
            Console.WriteLine("== " + title);
        }

        internal void Check(string name, bool passed, string detail = null)
        {
            if (!passed) Failures++;

            Console.WriteLine((passed ? "PASS  " : "FAIL  ") + name + (string.IsNullOrEmpty(detail) ? string.Empty : "  [" + detail + "]"));
        }

        internal void Skip(string name, string reason)
        {
            Skipped++;
            Console.WriteLine("SKIP  " + name + "  [" + reason + "]");
        }

        internal void Row(string status, string text)
        {
            if (status == DetectionRow.Unexpected) Failures++;

            if (status == DetectionRow.NotRun) Skipped++;

            Console.WriteLine(status.PadRight(12) + text);
        }

        internal void Info(string text)
        {
            Console.WriteLine("      " + text);
        }
    }
}
