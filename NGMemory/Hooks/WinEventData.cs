using System;

namespace NGMemory.Hooks
{
    /// <summary>
    /// One event delivered by a <see cref="WinEventHook"/>.
    /// </summary>
    public struct WinEventData
    {
        internal WinEventData(uint eventId, IntPtr window, int objectId, int childId, uint threadId, uint time)
        {
            EventId = eventId;
            Window = window;
            ObjectId = objectId;
            ChildId = childId;
            ThreadId = threadId;
            Time = time;
        }

        public uint EventId { get; }

        public IntPtr Window { get; }

        public int ObjectId { get; }

        public int ChildId { get; }

        public uint ThreadId { get; }

        /// <summary>
        /// Tick count in milliseconds at which the event was raised.
        /// </summary>
        public uint Time { get; }

        public DateTimeOffset Timestamp => HookClock.ToTimestamp(Time);
    }
}
