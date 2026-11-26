using System;
using System.Runtime.InteropServices;

namespace NGMemory.Hooks
{
    /// <summary>
    /// Observes all keyboard input of the desktop through WH_KEYBOARD_LL without changing it.
    /// The handler runs on the hook thread for every key transition and has to return quickly.
    /// </summary>
    public sealed class LowLevelKeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int InjectedFlag = 0x10;
        private const int AltDownFlag = 0x20;
        private const int KeyUpFlag = 0x80;
        private const int ScanCodeOffset = 4;
        private const int FlagsOffset = 8;
        private const int TimeOffset = 12;

        private readonly Action<LowLevelKeyboardData> handler;
        private readonly LowLevelHook hook;

        public LowLevelKeyboardHook(HookThread thread, Action<LowLevelKeyboardData> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            this.handler = handler;
            hook = new LowLevelHook(thread, WH_KEYBOARD_LL, OnInput);
        }

        public bool IsInstalled => hook.IsInstalled;

        public void Dispose()
        {
            hook.Dispose();
        }

        private void OnInput(int message, IntPtr data)
        {
            int flags = Marshal.ReadInt32(data, FlagsOffset);

            handler(new LowLevelKeyboardData(
                message,
                Marshal.ReadInt32(data, 0),
                Marshal.ReadInt32(data, ScanCodeOffset),
                (flags & KeyUpFlag) != 0,
                (flags & AltDownFlag) != 0,
                (flags & InjectedFlag) != 0,
                unchecked((uint)Marshal.ReadInt32(data, TimeOffset))));
        }
    }
}
