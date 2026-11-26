using System;
using System.Windows.Forms;

namespace ButtonListenerTest
{
    internal static class Program
    {
        internal const string TargetArgument = "target";
        internal const string InputArgument = "input";

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == TargetArgument)
            {
                new NativeDialog(NativeDialog.ClassicTitle, 470, false).ShowOnOwnThread();
                new NativeDialog(NativeDialog.ThemedTitle, 620, true).ShowOnOwnThread();
                Application.EnableVisualStyles();
                Application.Run(new TargetForm());

                return 0;
            }

            return RunTests(Array.IndexOf(args, InputArgument) >= 0, Array.Find(args, argument => argument.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)));
        }

        private static int RunTests(bool simulateInput, string targetExecutable)
        {
            var report = new TestReport();

            TestNative.SetProcessDPIAware();
            InputSimulator.Enabled = simulateInput;
            Console.WriteLine("ButtonListenerTest, " + (Environment.Is64BitProcess ? "x64" : "x86") + ", " + Environment.OSVersion.VersionString);
            Console.WriteLine(simulateInput
                ? "Mouse and keyboard input is simulated on the test's own windows. Do not use the machine while the test runs."
                : "Simulated mouse and keyboard input is left out. Start with '" + InputArgument + "' to include these cases.");

            using (TargetProcess target = TargetProcess.Start(targetExecutable))
            {
                report.Check("target process shows its three windows", target.IsReady, "process " + target.Id);

                if (target.IsReady)
                {
                    new DetectionCases(report, target).Run();
                    new LifecycleCases(report, target).Run();
                }
            }

            Console.WriteLine();
            Console.WriteLine(report.Failures + " failed, " + report.Skipped + " not run");

            return report.Failures;
        }
    }
}
