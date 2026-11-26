# NGMemory v1.3.0 Release Notes

Version 1.3.0 adds a listener for button clicks in other programs and the hook building blocks it is made of.

## Added

- `EasyButtonListener.Listen(...)` to set a listener by button handle, by window plus control ID, by window plus caption, or by window plus class name and caption
- `NGMemory.Listening.ButtonListener` with `ButtonListenerOptions`, `ButtonClick`, `ButtonClickDetection`, `ButtonClickSource`, and `ButtonListenerEndReason`
- Detection through `EVENT_OBJECT_INVOKED` (`SetWinEventHook`, out of context), through low-level mouse and keyboard hooks, or both merged without duplicate reports
- Callbacks on thread pool threads or through a `SynchronizationContext`, never on the hook thread
- Automatic end with a reason when the target window closes or its process exits
- `NGMemory.Hooks` with `HookThread`, `WinEventHook`, `LowLevelMouseHook`, and `LowLevelKeyboardHook` as reusable building blocks
- `ButtonListenerTest`, a test program that acts as its own foreign target

## Compatibility

Existing classes, signatures, and behavior are unchanged. The project continues to target .NET Framework 4.7.2.

Listener and target may differ in bitness. A target that runs with higher rights than the listening program cannot be observed.

## Known Limits

- A click sent by a program (`BM_CLICK`, `RemoteButton.Click`) is only recognized on controls that raise `EVENT_OBJECT_INVOKED`. Win32 buttons without visual styles and WinForms buttons do not raise it for such clicks.
- The keyboard part of the input hooks covers Space, Enter on the focused button, and Alt plus access key. It follows the usual dialog behavior and can differ from what a program really does.

See [Button Listener](listening.md) for details.

## Documentation

- [Button Listener](listening.md)
