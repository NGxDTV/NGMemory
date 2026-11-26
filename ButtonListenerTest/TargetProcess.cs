using System;
using System.Diagnostics;
using System.Reflection;
using NGMemory.Remote;
using NGMemory.Waiting;

namespace ButtonListenerTest
{
    internal sealed class TargetProcess : IDisposable
    {
        private readonly Process process;

        private TargetProcess(Process process)
        {
            this.process = process;
            Form = WaitForWindow(TargetForm.WindowTitle);
            ClassicDialog = WaitForWindow(NativeDialog.ClassicTitle);
            ThemedDialog = WaitForWindow(NativeDialog.ThemedTitle);
        }

        internal int Id => process.Id;

        internal IntPtr Form { get; }

        internal IntPtr ClassicDialog { get; }

        internal IntPtr ThemedDialog { get; }

        internal bool IsReady => Form != IntPtr.Zero && ClassicDialog != IntPtr.Zero && ThemedDialog != IntPtr.Zero;

        internal IntPtr List => ByClass(Form, "SysListView32");

        internal static TargetProcess Start(string executable)
        {
            var start = new ProcessStartInfo(executable ?? Assembly.GetExecutingAssembly().Location, Program.TargetArgument)
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };

            return new TargetProcess(Process.Start(start));
        }

        internal IntPtr FormButton(string caption)
        {
            foreach (IntPtr control in RemoteWindows.Descendants(Form))
            {
                if (RemoteWindows.Title(control) == caption) return control;
            }

            return IntPtr.Zero;
        }

        internal static IntPtr DialogButton(IntPtr dialog, int controlId)
        {
            return RemoteWindows.Control(dialog, controlId);
        }

        internal int FormCount(string name)
        {
            return Count(RemoteText.Get(ByClass(Form, ".EDIT.")), name);
        }

        internal static int DialogCount(IntPtr dialog, string name)
        {
            return Count(RemoteText.Get(RemoteWindows.Control(dialog, NativeDialog.CounterId)), name);
        }

        internal static bool ClickUntilCounted(IntPtr dialog, int controlId, string name)
        {
            var options = new WaitOptions { Timeout = TimeSpan.FromMilliseconds(500), PollInterval = TimeSpan.FromMilliseconds(25) };

            for (int attempt = 0; attempt < 3; attempt++)
            {
                int before = DialogCount(dialog, name);

                RemoteButton.Click(DialogButton(dialog, controlId));

                if (Waiter.Until(() => DialogCount(dialog, name) != before, options).Succeeded) return true;
            }

            return false;
        }

        internal void Kill()
        {
            if (!process.HasExited) process.Kill();

            process.WaitForExit(5000);
        }

        public void Dispose()
        {
            Kill();
            process.Dispose();
        }

        private IntPtr WaitForWindow(string title)
        {
            var query = new WindowQuery
            {
                ProcessId = process.Id,
                Title = title,
                TitleMatch = WindowTitleMatch.Exact,
                RequireVisible = true
            };

            return Waiter.ForWindow(query, new WaitOptions { Timeout = TimeSpan.FromSeconds(15), IgnoreTransientErrors = true }).Value;
        }

        private static IntPtr ByClass(IntPtr parent, string classPart)
        {
            foreach (IntPtr control in RemoteWindows.Descendants(parent))
            {
                if (RemoteWindows.ClassName(control).IndexOf(classPart, StringComparison.OrdinalIgnoreCase) >= 0) return control;
            }

            return IntPtr.Zero;
        }

        private static int Count(string counters, string name)
        {
            foreach (string pair in counters.Split(';'))
            {
                string[] parts = pair.Split('=');
                int value;

                if (parts.Length == 2 && parts[0] == name && int.TryParse(parts[1], out value)) return value;
            }

            return -1;
        }
    }
}
