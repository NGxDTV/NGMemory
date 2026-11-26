using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace NGMemory.Hooks
{
    /// <summary>
    /// Runs a dedicated background thread with a Windows message loop.
    /// Hooks that deliver their callbacks through messages are installed, called, and removed on this thread.
    /// </summary>
    public sealed class HookThread : IDisposable
    {
        private const uint WM_QUIT = 0x0012;
        private const uint WorkMessage = 0x8001;
        private const int JoinTimeout = 5000;
        private const int InvokePoll = 50;

        private static readonly IntPtr PerMonitorAwareV2 = new IntPtr(-4);
        private static readonly IntPtr PerMonitorAware = new IntPtr(-3);

        private readonly ConcurrentQueue<Action> work = new ConcurrentQueue<Action>();
        private readonly ManualResetEventSlim ready = new ManualResetEventSlim(false);
        private readonly Thread thread;
        private uint nativeId;
        private int stopping;

        public HookThread(string name = "NGMemory hook thread")
        {
            thread = new Thread(Run) { IsBackground = true, Name = name };
            thread.Start();
            ready.Wait();
            ready.Dispose();
        }

        /// <summary>
        /// True when the caller already runs on this hook thread.
        /// </summary>
        public bool IsCurrent => Thread.CurrentThread == thread;

        public bool IsRunning => Volatile.Read(ref stopping) == 0 && thread.IsAlive;

        /// <summary>
        /// Queues an action for the hook thread and returns at once.
        /// </summary>
        public bool Post(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            if (!IsRunning) return false;

            work.Enqueue(action);

            return HookNative.PostThreadMessage(nativeId, WorkMessage, IntPtr.Zero, IntPtr.Zero);
        }

        /// <summary>
        /// Queues an action for the hook thread after a delay.
        /// </summary>
        public void Post(Action action, TimeSpan delay)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            Timer timer = null;

            timer = new Timer(state =>
            {
                timer.Dispose();
                Post(action);
            }, null, Timeout.Infinite, Timeout.Infinite);

            timer.Change(delay, Timeout.InfiniteTimeSpan);
        }

        /// <summary>
        /// Runs an action on the hook thread and waits for it. Returns false when the thread has stopped.
        /// </summary>
        public bool Invoke(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            if (IsCurrent)
            {
                action();

                return true;
            }

            Exception error = null;

            using (var done = new ManualResetEventSlim(false))
            {
                bool queued = Post(() =>
                {
                    try
                    {
                        action();
                    }
                    catch (Exception caught)
                    {
                        error = caught;
                    }
                    finally
                    {
                        done.Set();
                    }
                });

                if (!queued) return false;

                while (!done.Wait(InvokePoll))
                {
                    if (!thread.IsAlive && !done.IsSet) return false;
                }
            }

            if (error != null) ExceptionDispatchInfo.Capture(error).Throw();

            return true;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref stopping, 1) != 0) return;

            HookNative.PostThreadMessage(nativeId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);

            if (!IsCurrent) thread.Join(JoinTimeout);
        }

        private void Run()
        {
            HookNative.Message message;

            nativeId = HookNative.GetCurrentThreadId();
            UsePhysicalCoordinates();
            HookNative.PeekMessage(out message, IntPtr.Zero, 0, 0, 0);
            ready.Set();

            while (HookNative.GetMessage(out message, IntPtr.Zero, 0, 0) > 0)
            {
                if (message.Window == IntPtr.Zero && message.Id == WorkMessage)
                {
                    Drain();

                    continue;
                }

                HookNative.TranslateMessage(ref message);
                HookNative.DispatchMessage(ref message);
            }

            Volatile.Write(ref stopping, 1);
            Drain();
        }

        private void Drain()
        {
            Action action;

            while (work.TryDequeue(out action)) action();
        }

        private static void UsePhysicalCoordinates()
        {
            try
            {
                if (HookNative.SetThreadDpiAwarenessContext(PerMonitorAwareV2) == IntPtr.Zero)
                {
                    HookNative.SetThreadDpiAwarenessContext(PerMonitorAware);
                }
            }
            catch (EntryPointNotFoundException)
            {
            }
        }
    }
}
