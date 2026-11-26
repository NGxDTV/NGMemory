using System;

namespace NGMemory.Hooks
{
    internal sealed class LowLevelHook : IDisposable
    {
        private readonly HookThread thread;
        private readonly Action<int, IntPtr> handler;
        private readonly HookNative.LowLevelProc callback;
        private IntPtr handle;

        internal LowLevelHook(HookThread thread, int hookId, Action<int, IntPtr> handler)
        {
            if (thread == null) throw new ArgumentNullException(nameof(thread));
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            this.thread = thread;
            this.handler = handler;
            callback = OnInput;

            thread.Invoke(() => handle = HookNative.SetWindowsHookEx(hookId, callback, HookNative.GetModuleHandle(null), 0));
        }

        internal bool IsInstalled => handle != IntPtr.Zero;

        public void Dispose()
        {
            thread.Invoke(Remove);
        }

        private void Remove()
        {
            IntPtr installed = handle;

            handle = IntPtr.Zero;

            if (installed != IntPtr.Zero) HookNative.UnhookWindowsHookEx(installed);
        }

        private IntPtr OnInput(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0 && handle != IntPtr.Zero) handler(unchecked((int)wParam.ToInt64()), lParam);

            return HookNative.CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        }
    }
}
