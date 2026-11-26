using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace ButtonListenerTest
{
    internal sealed class NativeDialog
    {
        internal const string ClassicTitle = "NGMemory Button Listener Classic Dialog";
        internal const string ThemedTitle = "NGMemory Button Listener Themed Dialog";
        internal const int NativeButtonId = 1001;
        internal const int OtherButtonId = 1002;
        internal const int CounterId = 1003;
        internal const string NativeText = "&Native";
        internal const string OtherText = "&Other";

        private const string ManifestFile = "VisualStyles.manifest";
        private const uint WM_INITDIALOG = 0x0110;
        private const uint WM_COMMAND = 0x0111;
        private const uint WS_TABSTOP = 0x00010000;
        private const uint WS_BORDER = 0x00800000;
        private const uint BS_DEFPUSHBUTTON = 0x0001;
        private const uint ES_AUTOHSCROLL = 0x0080;
        private const uint ES_READONLY = 0x0800;
        private const uint SWP_NOSIZE = 0x0001;
        private const int IDCANCEL = 2;

        private static readonly IntPtr TopMost = new IntPtr(-1);
        private static readonly IntPtr Failed = new IntPtr(-1);

        private readonly TargetNative.DialogProc procedure;
        private readonly string title;
        private readonly int top;
        private readonly bool themed;
        private int nativeClicks;
        private int otherClicks;

        internal NativeDialog(string title, int top, bool themed)
        {
            this.title = title;
            this.top = top;
            this.themed = themed;
            procedure = OnMessage;
        }

        internal void ShowOnOwnThread()
        {
            var thread = new Thread(Run) { IsBackground = true };

            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        private void Run()
        {
            byte[] template = new DialogTemplate(title, 220, 52, 3)
                .Item(DialogTemplate.ButtonClass, WS_TABSTOP, NativeButtonId, NativeText, 7, 7, 70, 16)
                .Item(DialogTemplate.ButtonClass, WS_TABSTOP | BS_DEFPUSHBUTTON, OtherButtonId, OtherText, 84, 7, 70, 16)
                .Item(DialogTemplate.EditClass, WS_BORDER | ES_AUTOHSCROLL | ES_READONLY, CounterId, string.Empty, 7, 30, 206, 14)
                .ToArray();
            IntPtr memory = Marshal.AllocHGlobal(template.Length);

            try
            {
                if (themed) UseVisualStyles();

                Marshal.Copy(template, 0, memory, template.Length);
                TargetNative.DialogBoxIndirectParam(TargetNative.GetModuleHandle(null), memory, IntPtr.Zero, procedure, IntPtr.Zero);
            }
            finally
            {
                Marshal.FreeHGlobal(memory);
            }
        }

        private static void UseVisualStyles()
        {
            var context = new TargetNative.ActivationContext
            {
                Size = Marshal.SizeOf(typeof(TargetNative.ActivationContext)),
                Source = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), ManifestFile)
            };
            IntPtr handle = TargetNative.CreateActCtx(ref context);
            IntPtr cookie;

            if (handle != Failed) TargetNative.ActivateActCtx(handle, out cookie);
        }

        private IntPtr OnMessage(IntPtr dialog, uint message, IntPtr wParam, IntPtr lParam)
        {
            if (message == WM_INITDIALOG)
            {
                TargetNative.SetWindowPos(dialog, TopMost, 80, top, 0, 0, SWP_NOSIZE);
                ShowCounters(dialog);

                return new IntPtr(1);
            }

            if (message != WM_COMMAND || ((wParam.ToInt64() >> 16) & 0xFFFF) != 0) return IntPtr.Zero;

            int id = (int)(wParam.ToInt64() & 0xFFFF);

            if (id == IDCANCEL) TargetNative.EndDialog(dialog, IntPtr.Zero);

            if (id == NativeButtonId) nativeClicks++;

            if (id == OtherButtonId) otherClicks++;

            ShowCounters(dialog);

            return new IntPtr(1);
        }

        private void ShowCounters(IntPtr dialog)
        {
            TargetNative.SetDlgItemText(dialog, CounterId, "Native=" + nativeClicks + ";Other=" + otherClicks);
        }
    }
}
