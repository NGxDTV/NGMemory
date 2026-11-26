using System;
using System.Runtime.InteropServices;
using System.Text;
using NGMemory.Hooks;
using NGMemory.Remote;

namespace NGMemory.Listening
{
    internal static class ButtonProbe
    {
        private const uint GA_PARENT = 1;
        private const uint GA_ROOT = 2;
        private const int GWL_STYLE = -16;
        private const int TypeMask = 0x000F;
        private const int VK_CONTROL = 0x11;
        private const int MaxDepth = 64;
        private const string NativeClass = "Button";

        private static readonly int[] EnterTypes = { 0x0, 0x1, 0xB, 0xC, 0xD, 0xE, 0xF };

        internal static bool IsAlive(IntPtr button, uint processId)
        {
            uint current;

            return RemoteNative.IsWindow(button) && RemoteNative.GetWindowThreadProcessId(button, out current) != 0 && current == processId;
        }

        internal static bool IsUsable(IntPtr button)
        {
            if (!RemoteNative.IsWindowVisible(button)) return false;

            IntPtr window = button;

            for (int depth = 0; window != IntPtr.Zero && depth < MaxDepth; depth++)
            {
                if (!RemoteNative.IsWindowEnabled(window)) return false;

                window = HookNative.GetAncestor(window, GA_PARENT);
            }

            return true;
        }

        internal static bool Covers(IntPtr button, IntPtr hit)
        {
            return hit != IntPtr.Zero && (hit == button || HookNative.IsChild(button, hit));
        }

        internal static bool HasFocus(IntPtr button)
        {
            var info = new HookNative.GuiThreadInfo { Size = Marshal.SizeOf(typeof(HookNative.GuiThreadInfo)) };

            return HookNative.GetGUIThreadInfo(0, ref info) && info.Focus == button;
        }

        internal static bool ClicksOnEnter(IntPtr button)
        {
            if (!string.Equals(RemoteWindows.ClassName(button), NativeClass, StringComparison.OrdinalIgnoreCase)) return true;

            int type = RemoteNative.GetWindowLong(button, GWL_STYLE) & TypeMask;

            return Array.IndexOf(EnterTypes, type) >= 0;
        }

        internal static bool HasAccessKey(IntPtr button, int virtualKey)
        {
            bool letterOrDigit = (virtualKey >= '0' && virtualKey <= '9') || (virtualKey >= 'A' && virtualKey <= 'Z');

            if (!letterOrDigit) return false;

            if (HookNative.GetForegroundWindow() != HookNative.GetAncestor(button, GA_ROOT)) return false;

            if (HookNative.GetAsyncKeyState(VK_CONTROL) < 0) return false;

            return ButtonCaption.AccessKey(Caption(button)) == (char)virtualKey;
        }

        private static string Caption(IntPtr button)
        {
            var text = new StringBuilder(260);

            return HookNative.InternalGetWindowText(button, text, text.Capacity) > 0 ? text.ToString() : string.Empty;
        }
    }
}
