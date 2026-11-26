using System;
using System.Collections.Concurrent;
using System.Threading;

namespace ButtonListenerTest
{
    internal sealed class TestSynchronizationContext : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<Action> work = new BlockingCollection<Action>();
        private readonly Thread thread;

        internal TestSynchronizationContext()
        {
            thread = new Thread(Run) { IsBackground = true };
            thread.Start();
        }

        internal int ThreadId => thread.ManagedThreadId;

        public override void Post(SendOrPostCallback callback, object state)
        {
            work.Add(() => callback(state));
        }

        public void Dispose()
        {
            work.CompleteAdding();
        }

        private void Run()
        {
            foreach (Action action in work.GetConsumingEnumerable()) action();
        }
    }
}
