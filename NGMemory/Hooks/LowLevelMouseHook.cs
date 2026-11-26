using System;
using System.Runtime.InteropServices;

namespace NGMemory.Hooks
{
    /// <summary>
    /// Observes all mouse input of the desktop through WH_MOUSE_LL without changing it.
    /// The handler runs on the hook thread for every mouse message and has to return quickly.
    /// </summary>
    public sealed class LowLevelMouseHook : IDisposable
    {
        private const int WH_MOUSE_LL = 14;
        private const int InjectedFlag = 0x01;
        private const int FlagsOffset = 12;
        private const int TimeOffset = 16;

        private readonly Action<LowLevelMouseData> handler;
        private readonly LowLevelHook hook;

        public LowLevelMouseHook(HookThread thread, Action<LowLevelMouseData> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            this.handler = handler;
            hook = new LowLevelHook(thread, WH_MOUSE_LL, OnInput);
        }

        public bool IsInstalled => hook.IsInstalled;

        public void Dispose()
        {
            hook.Dispose();
        }

        private void OnInput(int message, IntPtr data)
        {
            handler(new LowLevelMouseData(
                message,
                Marshal.ReadInt32(data, 0),
                Marshal.ReadInt32(data, 4),
                (Marshal.ReadInt32(data, FlagsOffset) & InjectedFlag) != 0,
                unchecked((uint)Marshal.ReadInt32(data, TimeOffset))));
        }
    }
}
