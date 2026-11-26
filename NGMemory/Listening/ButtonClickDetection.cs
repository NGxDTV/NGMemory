namespace NGMemory.Listening
{
    /// <summary>
    /// Selects how a <see cref="ButtonListener"/> recognizes clicks.
    /// </summary>
    public enum ButtonClickDetection
    {
        /// <summary>
        /// Uses the invoked event and the input hooks together and reports every click once.
        /// </summary>
        Auto,

        /// <summary>
        /// Only EVENT_OBJECT_INVOKED of the control. Installs no input hooks.
        /// </summary>
        InvokedEvent,

        /// <summary>
        /// Only the low-level mouse and keyboard hooks.
        /// </summary>
        InputHooks
    }
}
