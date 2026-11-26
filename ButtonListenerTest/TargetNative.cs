using System;
using System.Runtime.InteropServices;

namespace ButtonListenerTest
{
    internal static class TargetNative
    {
        internal delegate IntPtr DialogProc(IntPtr dialog, uint message, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct ActivationContext
        {
            public int Size;
            public uint Flags;
            public string Source;
            public ushort ProcessorArchitecture;
            public ushort LanguageId;
            public string AssemblyDirectory;
            public IntPtr ResourceName;
            public string ApplicationName;
            public IntPtr Module;
        }

        [DllImport("user32.dll", EntryPoint = "DialogBoxIndirectParamW")]
        internal static extern IntPtr DialogBoxIndirectParam(IntPtr instance, IntPtr template, IntPtr parent, DialogProc procedure, IntPtr parameter);

        [DllImport("user32.dll")]
        internal static extern bool EndDialog(IntPtr dialog, IntPtr result);

        [DllImport("user32.dll", EntryPoint = "SetDlgItemTextW", CharSet = CharSet.Unicode)]
        internal static extern bool SetDlgItemText(IntPtr dialog, int controlId, string text);

        [DllImport("user32.dll")]
        internal static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

        [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
        internal static extern IntPtr GetModuleHandle(string moduleName);

        [DllImport("kernel32.dll", EntryPoint = "CreateActCtxW", CharSet = CharSet.Unicode)]
        internal static extern IntPtr CreateActCtx(ref ActivationContext context);

        [DllImport("kernel32.dll")]
        internal static extern bool ActivateActCtx(IntPtr context, out IntPtr cookie);
    }
}
