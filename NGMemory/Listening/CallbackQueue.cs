using System;
using System.Collections.Generic;
using System.Threading;

namespace NGMemory.Listening
{
    internal sealed class CallbackQueue
    {
        private readonly Queue<Action> pending = new Queue<Action>();
        private readonly SynchronizationContext context;
        private bool running;

        internal CallbackQueue(SynchronizationContext context)
        {
            this.context = context;
        }

        internal void Enqueue(Action callback)
        {
            lock (pending)
            {
                pending.Enqueue(callback);

                if (running) return;

                running = true;
            }

            ThreadPool.QueueUserWorkItem(Pump);
        }

        private void Pump(object state)
        {
            Action callback;

            while (TryTake(out callback))
            {
                try
                {
                    Deliver(callback);
                }
                catch (Exception)
                {
                    ThreadPool.QueueUserWorkItem(Pump);

                    throw;
                }
            }
        }

        private bool TryTake(out Action callback)
        {
            lock (pending)
            {
                running = pending.Count > 0;
                callback = running ? pending.Dequeue() : null;

                return running;
            }
        }

        private void Deliver(Action callback)
        {
            if (context == null)
            {
                callback();

                return;
            }

            context.Post(state => ((Action)state)(), callback);
        }
    }
}
