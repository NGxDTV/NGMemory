using System;
using System.Threading;
using NGMemory.Listening;
using NGMemory.Remote;

namespace NGMemory.Easy
{
    /// <summary>
    /// Einfache Helfer, um Klicks auf Buttons fremder Programme zu erkennen.
    /// Für alle Einstellungen steht NGMemory.Listening.ButtonListener zur Verfügung.
    /// </summary>
    public static class EasyButtonListener
    {
        /// <summary>
        /// Setzt einen Listener auf den Button mit diesem Handle.
        /// Der Rückgabewert entfernt den Listener über Dispose.
        /// </summary>
        public static ButtonListener Listen(
            IntPtr button,
            Action<ButtonClick> onClick,
            ButtonClickDetection detection = ButtonClickDetection.Auto,
            SynchronizationContext context = null,
            Action<ButtonListenerEndReason> onEnded = null)
        {
            return ButtonListener.Start(button, onClick, new ButtonListenerOptions
            {
                Detection = detection,
                SynchronizationContext = context,
                Ended = onEnded
            });
        }

        /// <summary>
        /// Setzt einen Listener auf den Button mit dieser Control-ID innerhalb eines Fensters.
        /// </summary>
        public static ButtonListener Listen(
            IntPtr window,
            int controlId,
            Action<ButtonClick> onClick,
            ButtonClickDetection detection = ButtonClickDetection.Auto,
            SynchronizationContext context = null,
            Action<ButtonListenerEndReason> onEnded = null)
        {
            return Listen(RemoteWindows.Control(window, controlId), onClick, detection, context, onEnded);
        }

        /// <summary>
        /// Setzt einen Listener auf den sichtbaren Button mit dieser Beschriftung innerhalb eines Fensters.
        /// Zugriffstasten-Markierungen (&amp;) und Groß-/Kleinschreibung werden ignoriert; ein exakter Treffer hat Vorrang vor einem Teiltreffer.
        /// </summary>
        public static ButtonListener Listen(
            IntPtr window,
            string text,
            Action<ButtonClick> onClick,
            ButtonClickDetection detection = ButtonClickDetection.Auto,
            SynchronizationContext context = null,
            Action<ButtonListenerEndReason> onEnded = null)
        {
            return Listen(ButtonLocator.Find(window, null, text), onClick, detection, context, onEnded);
        }

        /// <summary>
        /// Setzt einen Listener auf das sichtbare Steuerelement mit diesem Klassennamen und optional dieser Beschriftung innerhalb eines Fensters.
        /// Der Klassenname wird exakt verglichen, ohne Beachtung der Groß-/Kleinschreibung.
        /// </summary>
        public static ButtonListener Listen(
            IntPtr window,
            string className,
            string text,
            Action<ButtonClick> onClick,
            ButtonClickDetection detection = ButtonClickDetection.Auto,
            SynchronizationContext context = null,
            Action<ButtonListenerEndReason> onEnded = null)
        {
            return Listen(ButtonLocator.Find(window, className, text), onClick, detection, context, onEnded);
        }
    }
}
