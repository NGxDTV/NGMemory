using System;
using NGMemory.Easy;
using NGMemory.Listening;

namespace ButtonListenerTest
{
    internal sealed class ListenerSet : IDisposable
    {
        private readonly ButtonListener[] listeners;

        internal ListenerSet(IntPtr button)
        {
            listeners = new[]
            {
                EasyButtonListener.Listen(button, Auto.Clicked, ButtonClickDetection.Auto, null, Auto.Ended),
                EasyButtonListener.Listen(button, Invoked.Clicked, ButtonClickDetection.InvokedEvent, null, Invoked.Ended),
                EasyButtonListener.Listen(button, Input.Clicked, ButtonClickDetection.InputHooks, null, Input.Ended)
            };
        }

        internal ClickRecorder Auto { get; } = new ClickRecorder();

        internal ClickRecorder Invoked { get; } = new ClickRecorder();

        internal ClickRecorder Input { get; } = new ClickRecorder();

        internal bool AllListening => Array.TrueForAll(listeners, listener => listener.IsListening);

        internal bool NoneListening => Array.TrueForAll(listeners, listener => !listener.IsListening);

        internal bool AllEndedWith(ButtonListenerEndReason reason)
        {
            return Array.TrueForAll(listeners, listener => listener.EndReason == reason);
        }

        internal void Clear()
        {
            Auto.Take();
            Invoked.Take();
            Input.Take();
        }

        public void Dispose()
        {
            foreach (ButtonListener listener in listeners) listener.Dispose();
        }
    }
}
