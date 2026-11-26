using System;
using NGMemory.Remote;

namespace NGMemory.Listening
{
    internal static class ButtonLocator
    {
        internal static IntPtr Find(IntPtr window, string className, string text)
        {
            if (className == null && text == null) return IntPtr.Zero;

            string wanted = text == null ? null : ButtonCaption.Plain(text);
            IntPtr partial = IntPtr.Zero;

            foreach (IntPtr control in RemoteWindows.Descendants(window))
            {
                if (!RemoteNative.IsWindowVisible(control)) continue;

                if (className != null && !string.Equals(RemoteWindows.ClassName(control), className, StringComparison.OrdinalIgnoreCase)) continue;

                if (wanted == null) return control;

                string caption = ButtonCaption.Plain(RemoteWindows.Title(control));

                if (string.Equals(caption, wanted, StringComparison.OrdinalIgnoreCase)) return control;

                bool contains = wanted.Length > 0 && caption.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0;

                if (contains && partial == IntPtr.Zero) partial = control;
            }

            return partial;
        }
    }
}
