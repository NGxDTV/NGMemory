namespace NGMemory.Listening
{
    /// <summary>
    /// Describes which observation reported a button click.
    /// </summary>
    public enum ButtonClickSource
    {
        /// <summary>
        /// The control itself announced the click with EVENT_OBJECT_INVOKED.
        /// </summary>
        InvokedEvent,

        /// <summary>
        /// The left mouse button was pressed and released over the enabled button.
        /// </summary>
        Mouse,

        /// <summary>
        /// Space, Enter, or the access key was used on the enabled button.
        /// </summary>
        Keyboard
    }
}
