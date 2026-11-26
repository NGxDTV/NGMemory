using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using NGMemory.Easy;
using NGMemory.Listening;
using NGMemory.Remote;
using NGMemory.Waiting;

namespace ButtonListenerTest
{
    internal sealed class LifecycleCases
    {
        private const int Cycles = 200;

        private readonly TestReport report;
        private readonly TargetProcess target;
        private readonly IntPtr native;
        private readonly IntPtr other;

        internal LifecycleCases(TestReport report, TargetProcess target)
        {
            this.report = report;
            this.target = target;
            native = TargetProcess.DialogButton(target.ThemedDialog, NativeDialog.NativeButtonId);
            other = TargetProcess.DialogButton(target.ThemedDialog, NativeDialog.OtherButtonId);
        }

        internal void Run()
        {
            Lookup();
            Removal();
            CallbackThreads();
            SlowCallback();
            BeforeAndAfter();
            Leaks();
            WindowClosed();
            ProcessExit();
        }

        private void Lookup()
        {
            report.Section("Easy API lookup");

            var missing = new ClickRecorder();

            using (ButtonListener byId = EasyButtonListener.Listen(target.ThemedDialog, NativeDialog.NativeButtonId, click => { }))
            using (ButtonListener byText = EasyButtonListener.Listen(target.Form, "standard", click => { }))
            using (ButtonListener byClass = EasyButtonListener.Listen(target.ThemedDialog, "Button", "Other", click => { }))
            using (ButtonListener none = EasyButtonListener.Listen(IntPtr.Zero, missing.Clicked, onEnded: missing.Ended))
            using (ButtonListener unknown = EasyButtonListener.Listen(target.Form, "no such caption", click => { }))
            {
                report.Check("window + control ID", byId.IsListening && byId.Button == native);
                report.Check("window + caption without access key marker", byText.IsListening && byText.Button == target.FormButton(TargetForm.StandardText));
                report.Check("window + class name + caption", byClass.IsListening && byClass.Button == other);
                report.Check("Auto uses invoked event and input hooks", byId.UsesInvokedEvent && byId.UsesInputHooks, "event " + byId.UsesInvokedEvent + ", input " + byId.UsesInputHooks);
                report.Check("zero handle ends with TargetMissing", !none.IsListening && none.EndReason == ButtonListenerEndReason.TargetMissing);
                report.Check("unknown caption ends with TargetMissing", unknown.EndReason == ButtonListenerEndReason.TargetMissing);
                report.Check("TargetMissing is reported through the callback", Eventually(() => missing.Ends.SequenceEqual(new[] { ButtonListenerEndReason.TargetMissing })));
            }

            bool rejected = false;

            try
            {
                EasyButtonListener.Listen(native, null);
            }
            catch (ArgumentNullException)
            {
                rejected = true;
            }

            report.Check("null callback is rejected", rejected);
        }

        private void Removal()
        {
            report.Section("Removal");

            var recorder = new ClickRecorder();
            ButtonListener listener = EasyButtonListener.Listen(native, recorder.Clicked, onEnded: recorder.Ended);

            ClickNative();
            report.Check("click before Dispose is reported", Eventually(() => recorder.Count == 1), recorder.Count + " reported");

            listener.Dispose();
            listener.Dispose();
            ClickNative();
            Thread.Sleep(700);

            report.Check("no report after Dispose", recorder.Count == 1, recorder.Count + " reported");
            report.Check("state after Dispose", !listener.IsListening && listener.EndReason == ButtonListenerEndReason.Disposed && !listener.UsesInvokedEvent && !listener.UsesInputHooks);
            report.Check("end is reported once", recorder.Ends.SequenceEqual(new[] { ButtonListenerEndReason.Disposed }), recorder.Ends.Length + " notifications");
        }

        private void CallbackThreads()
        {
            report.Section("Callback threads");

            var pooled = new List<bool>();
            var recorder = new ClickRecorder();

            using (var context = new TestSynchronizationContext())
            {
                using (EasyButtonListener.Listen(native, click => { lock (pooled) pooled.Add(Thread.CurrentThread.IsThreadPoolThread); }))
                using (EasyButtonListener.Listen(native, recorder.Clicked, context: context))
                {
                    ClickNative();
                    report.Check("default delivery uses a thread pool thread", Eventually(() => { lock (pooled) return pooled.SequenceEqual(new[] { true }); }));
                    report.Check("SynchronizationContext delivery uses its thread", Eventually(() => recorder.Count == 1) && recorder.Threads.SequenceEqual(new[] { context.ThreadId }));
                }
            }
        }

        private void SlowCallback()
        {
            report.Section("Slow callback");

            var slow = new ClickRecorder();
            var fast = new ClickRecorder();
            var watch = new Stopwatch();
            long fastAfter = -1;

            using (EasyButtonListener.Listen(native, click => { Thread.Sleep(1500); slow.Clicked(click); }))
            using (EasyButtonListener.Listen(other, click => { fastAfter = watch.ElapsedMilliseconds; fast.Clicked(click); }))
            {
                ClickNative();
                ClickNative();
                Thread.Sleep(200);
                watch.Start();
                ClickOther();

                report.Check("other listener is served while a callback blocks", Eventually(() => fast.Count == 1, 1000) && slow.Count == 0, "after " + fastAfter + " ms");
                report.Check("blocked listener receives its clicks in order afterwards", Eventually(() => slow.Count == 2, 5000), slow.Count + " reported");
            }
        }

        private void BeforeAndAfter()
        {
            report.Section("Before/after pattern with Waiter and RemoteListView");

            IntPtr work = target.FormButton(TargetForm.WorkText);
            IntPtr list = target.List;
            int rowsBefore = -1;
            RemoteListContent after = null;
            WaitResult<int> finished = null;

            using (var done = new ManualResetEventSlim(false))
            using (EasyButtonListener.Listen(work, click =>
            {
                rowsBefore = RemoteListView.Read(list).Rows.Count;
                finished = Waiter.ForValue(() => RemoteListView.Count(list), count => count > rowsBefore, new WaitOptions { Timeout = TimeSpan.FromSeconds(5), PollInterval = TimeSpan.FromMilliseconds(50) });
                after = RemoteListView.Read(list);
                done.Set();
            }))
            {
                if (!InputSimulator.Click(work))
                {
                    report.Skip("before/after", InputSimulator.Enabled ? "mouse input could not be delivered safely" : "simulated input is switched off");

                    return;
                }

                bool completed = done.Wait(8000);

                report.Check("callback ran and the wait succeeded", completed && finished != null && finished.Succeeded, finished == null ? "no result" : finished.Outcome + " after " + (int)finished.Elapsed.TotalMilliseconds + " ms");
                report.Check("one new row between before and after", completed && after.Rows.Count == rowsBefore + 1, rowsBefore + " -> " + (after == null ? -1 : after.Rows.Count));
                report.Check("new row is readable", completed && after.Cell(after.Rows.Count - 1, after.ColumnIndex("Entry")) == "Entry " + after.Rows.Count);
            }
        }

        private void Leaks()
        {
            report.Section("Repeated set and remove (" + Cycles + " cycles each)");

            Cycle(5);

            Snapshot before = Snapshot.Take();
            var watch = Stopwatch.StartNew();

            Cycle(Cycles);

            long alone = watch.ElapsedMilliseconds;

            using (EasyButtonListener.Listen(other, click => { }))
            {
                watch.Restart();
                Cycle(Cycles);
            }

            long shared = watch.ElapsedMilliseconds;

            Thread.Sleep(500);

            Snapshot after = Snapshot.Take();

            report.Info("with hook thread start/stop per cycle: " + alone + " ms, with a second listener kept alive: " + shared + " ms");
            report.Check("threads", after.Threads <= before.Threads + 2, before.Threads + " -> " + after.Threads);
            report.Check("kernel handles", after.Handles <= before.Handles + 40, before.Handles + " -> " + after.Handles);
            report.Check("USER objects", after.UserObjects <= before.UserObjects + 2, before.UserObjects + " -> " + after.UserObjects);

            var recorder = new ClickRecorder();

            using (EasyButtonListener.Listen(native, recorder.Clicked))
            {
                ClickNative();
                report.Check("listener still works after the cycles", Eventually(() => recorder.Count == 1));
            }
        }

        private void WindowClosed()
        {
            report.Section("Target window closes, process keeps running");

            using (var set = new ListenerSet(native))
            {
                var watch = Stopwatch.StartNew();

                RemoteWindows.Close(target.ThemedDialog);

                bool ended = Eventually(() => set.NoneListening, 3000);

                report.Check("all three listeners end with TargetClosed", ended && set.AllEndedWith(ButtonListenerEndReason.TargetClosed), "after " + watch.ElapsedMilliseconds + " ms");
                report.Check("each end is reported once", Eventually(() => EndedOnce(set, ButtonListenerEndReason.TargetClosed)));
                report.Check("target process still runs", RemoteWindows.IsAlive(target.Form));
            }
        }

        private void ProcessExit()
        {
            report.Section("Target process ends");

            using (var set = new ListenerSet(target.FormButton(TargetForm.StandardText)))
            {
                report.Check("listeners attached", set.AllListening);

                var watch = Stopwatch.StartNew();

                target.Kill();

                bool ended = Eventually(() => set.NoneListening, 3000);

                report.Check("all three listeners end with TargetClosed", ended && set.AllEndedWith(ButtonListenerEndReason.TargetClosed), "after " + watch.ElapsedMilliseconds + " ms");
                report.Check("each end is reported once", Eventually(() => EndedOnce(set, ButtonListenerEndReason.TargetClosed)));
            }
        }

        private void ClickNative()
        {
            TargetProcess.ClickUntilCounted(target.ThemedDialog, NativeDialog.NativeButtonId, "Native");
        }

        private void ClickOther()
        {
            TargetProcess.ClickUntilCounted(target.ThemedDialog, NativeDialog.OtherButtonId, "Other");
        }

        private void Cycle(int count)
        {
            for (int i = 0; i < count; i++)
            {
                EasyButtonListener.Listen(native, click => { }).Dispose();
            }
        }

        private static bool EndedOnce(ListenerSet set, ButtonListenerEndReason reason)
        {
            var expected = new[] { reason };

            return set.Auto.Ends.SequenceEqual(expected) && set.Invoked.Ends.SequenceEqual(expected) && set.Input.Ends.SequenceEqual(expected);
        }

        private static bool Eventually(Func<bool> condition, int timeout = 2000)
        {
            return Waiter.Until(condition, new WaitOptions { Timeout = TimeSpan.FromMilliseconds(timeout), PollInterval = TimeSpan.FromMilliseconds(20) }).Succeeded;
        }

        private struct Snapshot
        {
            internal int Threads;
            internal int Handles;
            internal uint UserObjects;

            internal static Snapshot Take()
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();

                using (Process process = Process.GetCurrentProcess())
                {
                    return new Snapshot
                    {
                        Threads = process.Threads.Count,
                        Handles = process.HandleCount,
                        UserObjects = TestNative.GetGuiResources(process.Handle, TestNative.GR_USEROBJECTS)
                    };
                }
            }
        }
    }
}
