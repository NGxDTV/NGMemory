namespace NGMemory.Listening
{
    /// <summary>
    /// Describes why a <see cref="ButtonListener"/> no longer listens.
    /// </summary>
    public enum ButtonListenerEndReason
    {
        None,
        Disposed,
        TargetClosed,
        TargetMissing,
        HookFailed
    }
}
