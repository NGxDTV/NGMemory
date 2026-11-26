using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NGMemory.Listening;

namespace ButtonListenerTest
{
    internal sealed class ClickRecorder
    {
        private readonly List<ButtonClick> clicks = new List<ButtonClick>();
        private readonly List<ButtonListenerEndReason> ends = new List<ButtonListenerEndReason>();
        private readonly List<int> threads = new List<int>();

        internal int Count
        {
            get { lock (clicks) return clicks.Count; }
        }

        internal ButtonListenerEndReason[] Ends
        {
            get { lock (clicks) return ends.ToArray(); }
        }

        internal int[] Threads
        {
            get { lock (clicks) return threads.Distinct().ToArray(); }
        }

        internal void Clicked(ButtonClick click)
        {
            lock (clicks)
            {
                clicks.Add(click);
                threads.Add(Thread.CurrentThread.ManagedThreadId);
            }
        }

        internal void Ended(ButtonListenerEndReason reason)
        {
            lock (clicks) ends.Add(reason);
        }

        internal ButtonClick[] Take()
        {
            lock (clicks)
            {
                ButtonClick[] taken = clicks.ToArray();

                clicks.Clear();

                return taken;
            }
        }
    }
}
