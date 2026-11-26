using System;
using System.Collections.Generic;
using System.Threading;
using NGMemory.Hooks;

namespace NGMemory.Listening
{
    internal sealed class ButtonListenerSession : IDisposable
    {
        private static readonly TimeSpan WatchInterval = TimeSpan.FromMilliseconds(250);

        private readonly HookThread thread = new HookThread("NGMemory button listener");
        private readonly List<ButtonWatch> watches = new List<ButtonWatch>();
        private readonly Action checkTargets;
        private readonly Timer watchdog;
        private LowLevelMouseHook mouse;
        private LowLevelKeyboardHook keyboard;
        private int inputUsers;

        internal ButtonListenerSession()
        {
            checkTargets = CheckTargets;
            watchdog = new Timer(state => thread.Post(checkTargets), null, WatchInterval, WatchInterval);
        }

        internal bool Add(ButtonWatch watch)
        {
            bool added = false;

            return thread.Invoke(() => added = Attach(watch)) && added;
        }

        internal void Remove(ButtonWatch watch)
        {
            thread.Invoke(() => Detach(watch));
        }

        public void Dispose()
        {
            watchdog.Dispose();
            thread.Invoke(DetachAll);
            thread.Dispose();
        }

        private bool Attach(ButtonWatch watch)
        {
            bool usesEvent = watch.WantsEvent && watch.HookEvent(thread);
            bool usesInput = watch.WantsInput && AcquireInput();

            if (!usesEvent && !usesInput) return false;

            watch.Bind(thread, usesInput);
            watches.Add(watch);

            return true;
        }

        private void Detach(ButtonWatch watch)
        {
            if (!watches.Remove(watch)) return;

            if (watch.UsesInput) ReleaseInput();

            watch.Unhook();
        }

        private void DetachAll()
        {
            foreach (ButtonWatch watch in watches.ToArray()) Detach(watch);
        }

        private bool AcquireInput()
        {
            if (inputUsers == 0)
            {
                mouse = new LowLevelMouseHook(thread, OnMouse);
                keyboard = new LowLevelKeyboardHook(thread, OnKey);
            }

            if (mouse.IsInstalled)
            {
                inputUsers++;

                return true;
            }

            if (inputUsers == 0) RemoveInput();

            return false;
        }

        private void ReleaseInput()
        {
            if (--inputUsers == 0) RemoveInput();
        }

        private void RemoveInput()
        {
            mouse.Dispose();
            keyboard.Dispose();
            mouse = null;
            keyboard = null;
        }

        private void CheckTargets()
        {
            foreach (ButtonWatch watch in watches.ToArray())
            {
                if (!ButtonProbe.IsAlive(watch.Button, watch.ProcessId)) watch.Closed();
            }
        }

        private void OnMouse(LowLevelMouseData data)
        {
            bool down = data.Message == LowLevelMouseData.LeftButtonDown;

            if (!down && data.Message != LowLevelMouseData.LeftButtonUp) return;

            IntPtr hit = HookNative.WindowFromPoint(new HookNative.Point { X = data.X, Y = data.Y });

            for (int i = 0; i < watches.Count; i++)
            {
                if (!watches[i].UsesInput) continue;

                if (down) watches[i].MouseDown(hit);
                else watches[i].MouseUp(hit, data.Time);
            }
        }

        private void OnKey(LowLevelKeyboardData data)
        {
            for (int i = 0; i < watches.Count; i++)
            {
                if (watches[i].UsesInput) watches[i].Key(data);
            }
        }
    }
}
