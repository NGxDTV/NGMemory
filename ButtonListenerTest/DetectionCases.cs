using System;
using System.Diagnostics;
using System.Threading;
using NGMemory.Remote;

namespace ButtonListenerTest
{
    internal sealed class DetectionCases
    {
        private const uint BM_CLICK = 0x00F5;
        private const int Settle = 600;
        private const int Attempts = 3;

        private readonly TestReport report;
        private readonly TargetProcess target;

        internal DetectionCases(TestReport report, TargetProcess target)
        {
            this.report = report;
            this.target = target;
        }

        internal void Run()
        {
            report.Section("Detection per control and trigger (expected: target/Auto/InvokedEvent/InputHooks)");

            Run(DialogSubject("Themed dialog button", target.ThemedDialog, new[]
            {
                "1/1/1/1", "1/1/1/1", "1/1/1/0", "1/1/1/0", "1/1/1/1", "1/1/0/1", "1/1/0/1", "0/0/0/0"
            }));
            Run(DialogSubject("Classic dialog button", target.ClassicDialog, new[]
            {
                "1/1/0/1", "1/1/0/1", "1/0/0/0", "1/0/0/0", "1/1/0/1", "1/1/0/1", "1/1/0/1", "0/0/0/0"
            }));
            Run(new DetectionSubject("WinForms system button", target.FormButton(TargetForm.SystemText), () => target.FormCount("System"), 'Y', new[]
            {
                "1/1/1/1", "1/1/1/1", "1/0/0/0", "1/0/0/0", "1/1/0/1", "1/1/0/1", "1/1/0/1", "0/0/0/0"
            }));
            Run(new DetectionSubject("WinForms standard button", target.FormButton(TargetForm.StandardText), () => target.FormCount("Standard"), 'S', new[]
            {
                "1/1/0/1", "1/1/0/1", "1/0/0/0", "1/0/0/0", "1/1/0/1", "1/1/0/1", "1/1/0/1", "0/0/0/0"
            }));
            Run(new DetectionSubject("Custom control", target.FormButton(TargetForm.CustomText), () => target.FormCount("Custom"), 0, new[]
            {
                "1/1/0/1", "1/1/0/1", "0/0/0/0", "0/0/0/0", null, null, null, "0/0/0/0"
            }));
            RunDisabled();
        }

        private static DetectionSubject DialogSubject(string name, IntPtr dialog, string[] expected)
        {
            return new DetectionSubject(name, TargetProcess.DialogButton(dialog, NativeDialog.NativeButtonId), () => TargetProcess.DialogCount(dialog, "Native"), 'N', expected);
        }

        private void Run(DetectionSubject subject)
        {
            IntPtr button = subject.Button;

            using (var set = new ListenerSet(button))
            {
                report.Check(subject.Name + ": three listeners attached", set.AllListening);

                Trigger(subject, set, 0, "mouse click", () => InputSimulator.Click(button));
                Trigger(subject, set, 1, "mouse click again", () => InputSimulator.Click(button));
                Trigger(subject, set, 2, "BM_CLICK posted", () => UntilCounted(subject, () => TestNative.PostMessage(button, BM_CLICK, IntPtr.Zero, IntPtr.Zero)));
                Trigger(subject, set, 3, "RemoteButton.Click", () => UntilCounted(subject, () => RemoteButton.Click(button)));
                Trigger(subject, set, 4, "Space with focus", () => InputSimulator.Key(button, InputSimulator.Space));
                Trigger(subject, set, 5, "Enter with focus", () => InputSimulator.Key(button, InputSimulator.Enter));
                Trigger(subject, set, 6, "Alt+access key", () => subject.AccessKey != 0 && InputSimulator.AccessKey(button, subject.AccessKey));
                Trigger(subject, set, 7, "press, release outside", () => InputSimulator.PressAndReleaseOutside(button));
            }
        }

        private void RunDisabled()
        {
            IntPtr button = target.FormButton(TargetForm.DisabledText);
            var subject = new DetectionSubject("Disabled button", button, () => target.FormCount("Disabled"), 0, new[] { "0/0/0/0", "0/0/0/0" });

            using (var set = new ListenerSet(button))
            {
                report.Check(subject.Name + ": three listeners attached", set.AllListening);
                report.Check(subject.Name + ": RemoteButton.Click refuses", !RemoteButton.Click(button));

                Trigger(subject, set, 0, "BM_CLICK posted", () => TestNative.PostMessage(button, BM_CLICK, IntPtr.Zero, IntPtr.Zero));
                Trigger(subject, set, 1, "mouse click", () => InputSimulator.ClickAt(button, target.Form));
            }
        }

        private void Trigger(DetectionSubject subject, ListenerSet set, int index, string name, Func<bool> action)
        {
            string label = subject.Name.PadRight(25) + name.PadRight(24);
            string expected = subject.Expected[index];

            if (expected == null) return;

            set.Clear();

            int before = subject.Count();

            if (!action())
            {
                report.Row(DetectionRow.NotRun, label + (InputSimulator.Enabled ? "input could not be delivered safely" : "simulated input is switched off"));

                return;
            }

            WaitForCount(subject, before);
            Thread.Sleep(Settle);

            var row = new DetectionRow(subject.Count() - before, set.Auto.Take(), set.Invoked.Take(), set.Input.Take());

            report.Row(row.Status(expected, subject.Button), label + row.Describe() + (row.Summary() == expected ? string.Empty : " | expected " + expected));
        }

        private static bool UntilCounted(DetectionSubject subject, Func<bool> send)
        {
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                int before = subject.Count();

                if (!send()) return false;

                if (WaitForCount(subject, before)) break;
            }

            return true;
        }

        private static bool WaitForCount(DetectionSubject subject, int before)
        {
            var watch = Stopwatch.StartNew();

            while (watch.ElapsedMilliseconds < 500 && subject.Count() == before) Thread.Sleep(25);

            return subject.Count() != before;
        }
    }
}
