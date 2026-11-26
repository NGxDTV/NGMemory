using System;
using NGMemory.Remote;

namespace NGMemory.Listening
{
    /// <summary>
    /// Watches one button of another program and reports its clicks until it is disposed or the button disappears.
    /// </summary>
    public sealed class ButtonListener : IDisposable
    {
        private readonly object sync = new object();
        private readonly Action<ButtonClick> clicked;
        private readonly Action<ButtonListenerEndReason> ended;
        private readonly CallbackQueue callbacks;
        private ButtonWatch watch;
        private volatile ButtonListenerEndReason endReason;

        private ButtonListener(IntPtr button, Action<ButtonClick> clicked, ButtonListenerOptions options)
        {
            Button = button;
            Detection = options.Detection;
            this.clicked = clicked;
            ended = options.Ended;
            callbacks = new CallbackQueue(options.SynchronizationContext);
        }

        public IntPtr Button { get; }

        public ButtonClickDetection Detection { get; }

        public bool IsListening => endReason == ButtonListenerEndReason.None;

        public ButtonListenerEndReason EndReason => endReason;

        /// <summary>
        /// True while EVENT_OBJECT_INVOKED of the target is observed.
        /// </summary>
        public bool UsesInvokedEvent => IsListening && watch != null && watch.UsesEvent;

        /// <summary>
        /// True while the low-level mouse and keyboard hooks are observed.
        /// </summary>
        public bool UsesInputHooks => IsListening && watch != null && watch.UsesInput;

        /// <summary>
        /// Starts listening. A missing button or a refused hook yields a listener that has already ended.
        /// </summary>
        public static ButtonListener Start(IntPtr button, Action<ButtonClick> onClick, ButtonListenerOptions options = null)
        {
            if (onClick == null) throw new ArgumentNullException(nameof(onClick));

            ButtonListenerOptions settings = ButtonListenerOptions.Snapshot(options);
            var listener = new ButtonListener(button, onClick, settings);

            listener.Begin(settings);

            return listener;
        }

        /// <summary>
        /// Stops listening. Clicks that were not delivered yet are dropped; a callback that is already running is not awaited.
        /// </summary>
        public void Dispose()
        {
            End(ButtonListenerEndReason.Disposed);
        }

        private void Begin(ButtonListenerOptions options)
        {
            ButtonListenerEndReason failure;

            lock (sync)
            {
                uint processId = 0;
                bool exists = Button != IntPtr.Zero && RemoteNative.IsWindow(Button) && RemoteNative.GetWindowThreadProcessId(Button, out processId) != 0;

                if (exists)
                {
                    var candidate = new ButtonWatch(Button, processId, options, Report, () => End(ButtonListenerEndReason.TargetClosed));

                    if (ButtonListenerHub.Attach(candidate))
                    {
                        watch = candidate;

                        return;
                    }
                }

                failure = exists ? ButtonListenerEndReason.HookFailed : ButtonListenerEndReason.TargetMissing;
            }

            End(failure);
        }

        private void End(ButtonListenerEndReason reason)
        {
            ButtonWatch attached;

            lock (sync)
            {
                if (endReason != ButtonListenerEndReason.None) return;

                endReason = reason;
                attached = watch;
            }

            if (attached != null) ButtonListenerHub.Detach(attached);

            if (ended != null) callbacks.Enqueue(() => ended(reason));
        }

        private void Report(ButtonClick click)
        {
            if (endReason == ButtonListenerEndReason.Disposed) return;

            callbacks.Enqueue(() =>
            {
                if (endReason != ButtonListenerEndReason.Disposed) clicked(click);
            });
        }
    }
}
