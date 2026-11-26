using System;
using System.Threading;

namespace NGMemory.Listening
{
    /// <summary>
    /// Controls detection and callback delivery of a <see cref="ButtonListener"/>.
    /// </summary>
    public sealed class ButtonListenerOptions
    {
        public ButtonListenerOptions()
        {
            Detection = ButtonClickDetection.Auto;
            ConfirmationWindow = TimeSpan.FromMilliseconds(250);
        }

        public ButtonClickDetection Detection { get; set; }

        /// <summary>
        /// Delivers the callbacks through this context, for example the one of a UI thread.
        /// Without a context they run one after another on thread pool threads.
        /// </summary>
        public SynchronizationContext SynchronizationContext { get; set; }

        /// <summary>
        /// Called once when the listener stops, with the reason.
        /// </summary>
        public Action<ButtonListenerEndReason> Ended { get; set; }

        /// <summary>
        /// Time span in which an input observation and an invoked event count as the same click.
        /// Only used by <see cref="ButtonClickDetection.Auto"/>.
        /// </summary>
        public TimeSpan ConfirmationWindow { get; set; }

        internal static ButtonListenerOptions Snapshot(ButtonListenerOptions options)
        {
            ButtonListenerOptions source = options ?? new ButtonListenerOptions();

            if (!Enum.IsDefined(typeof(ButtonClickDetection), source.Detection))
                throw new ArgumentOutOfRangeException(nameof(options), "Detection is not a known value.");

            if (source.ConfirmationWindow < TimeSpan.Zero || source.ConfirmationWindow.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(options), "ConfirmationWindow must be non-negative and below 25 days.");

            return new ButtonListenerOptions
            {
                Detection = source.Detection,
                SynchronizationContext = source.SynchronizationContext,
                Ended = source.Ended,
                ConfirmationWindow = source.ConfirmationWindow
            };
        }
    }
}
