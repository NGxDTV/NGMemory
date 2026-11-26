using System;

namespace NGMemory.Hooks
{
    /// <summary>
    /// Receives accessibility events of other processes through SetWinEventHook without loading code into them.
    /// The handler runs on the hook thread and has to return quickly.
    /// </summary>
    public sealed class WinEventHook : IDisposable
    {
        public const uint ObjectInvoked = 0x8013;

        private const uint OutOfContext = 0x0000;

        private readonly HookThread thread;
        private readonly Action<WinEventData> handler;
        private readonly HookNative.WinEventProc callback;
        private IntPtr handle;

        public WinEventHook(HookThread thread, uint eventMin, uint eventMax, int processId, int threadId, Action<WinEventData> handler)
        {
            if (thread == null) throw new ArgumentNullException(nameof(thread));
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            this.thread = thread;
            this.handler = handler;
            callback = OnEvent;

            thread.Invoke(() => handle = HookNative.SetWinEventHook(eventMin, eventMax, IntPtr.Zero, callback, (uint)processId, (uint)threadId, OutOfContext));
        }

        public bool IsInstalled => handle != IntPtr.Zero;

        public void Dispose()
        {
            thread.Invoke(Remove);
        }

        private void Remove()
        {
            IntPtr installed = handle;

            handle = IntPtr.Zero;

            if (installed != IntPtr.Zero) HookNative.UnhookWinEvent(installed);
        }

        private void OnEvent(IntPtr hook, uint eventId, IntPtr window, int objectId, int childId, uint threadId, uint time)
        {
            if (hook != handle) return;

            handler(new WinEventData(eventId, window, objectId, childId, threadId, time));
        }
    }
}
