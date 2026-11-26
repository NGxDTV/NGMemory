using System;

namespace NGMemory.Listening
{
    /// <summary>
    /// Describes one recognized click on a watched button.
    /// </summary>
    public sealed class ButtonClick
    {
        internal ButtonClick(IntPtr button, ButtonClickSource source, DateTimeOffset timestamp)
        {
            Button = button;
            Source = source;
            Timestamp = timestamp;
        }

        public IntPtr Button { get; }

        public ButtonClickSource Source { get; }

        /// <summary>
        /// Time of the input or of the event in the target, not of the callback.
        /// </summary>
        public DateTimeOffset Timestamp { get; }
    }
}
