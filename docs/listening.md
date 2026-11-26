# Button Listener

`NGMemory.Listening` reports when a button in another program is clicked. Nothing is loaded into the target process: the library observes it from outside and calls your callback.

```csharp
using NGMemory.Easy;
using NGMemory.Listening;
```

## Quick Start

```csharp
IntPtr window = EasyWindow.Find("myapp");

ButtonListener listener = EasyButtonListener.Listen(window, "Save", click =>
{
    Console.WriteLine(click.Timestamp + " " + click.Button + " " + click.Source);
});

// later
listener.Dispose();
```

`EasyButtonListener.Listen` finds the button in four ways:

```csharp
EasyButtonListener.Listen(button, onClick);                    // handle of the button
EasyButtonListener.Listen(window, 1001, onClick);              // window + control ID
EasyButtonListener.Listen(window, "Save", onClick);            // window + caption
EasyButtonListener.Listen(window, "Button", "Save", onClick);  // window + class name + caption
```

- Captions ignore access key markers (`&`) and case. An exact match wins over a partial match. Only visible controls are considered.
- The class name is compared exactly, ignoring case. Pass `null` as caption to take the first visible control of that class.
- Optional arguments of every overload: `detection`, `context`, `onEnded`.

The return value is a `ButtonListener`. It implements `IDisposable`; `Dispose` removes the listener. A listener that is never disposed keeps listening until the button disappears.

`ButtonClick` carries:

- `Button`: handle of the button
- `Source`: `InvokedEvent`, `Mouse`, or `Keyboard`
- `Timestamp`: time of the input or of the event in the target, not of the callback

## How A Click Is Recognized

| `ButtonClickDetection` | What is observed |
| --- | --- |
| `InvokedEvent` | `EVENT_OBJECT_INVOKED` of the target process through `SetWinEventHook` (`WINEVENT_OUTOFCONTEXT`), filtered by process and button handle. Installs no input hooks. |
| `InputHooks` | Low-level mouse and keyboard hooks (`WH_MOUSE_LL`, `WH_KEYBOARD_LL`). |
| `Auto` (default) | Both together. Every click is reported once. |

The invoked event is raised by the control itself, so it also covers clicks that no input hook can see. Not every control raises it. The input hooks work for any window, but they only infer the click from the input:

- **Mouse**: the left button is pressed over the button and released over it (`WindowFromPoint`), and the button and all its parents are enabled and visible at both moments. Pressing and releasing somewhere else is not a click.
- **Space**: pressed and released while the button has the keyboard focus in the foreground window.
- **Enter**: pressed while the button has the keyboard focus in the foreground window. Check boxes and radio buttons of the window class `Button` are left out, because Enter triggers the default button there.
- **Access key**: Alt plus the letter or digit marked with `&` in the caption, while the window of the button is the foreground window.

What the input hooks do not recognize:

- Clicks sent by a program (`BM_CLICK`, `RemoteButton.Click`, UI Automation)
- Enter while another control has the focus (default button) and Esc (cancel button)
- An access key pressed without Alt, and access keys that are not a letter or digit from A to Z or 0 to 9
- Touch and pen input and swapped mouse buttons are untested

The keyboard rules describe the usual behavior of dialogs and forms. A program is free to handle keys differently: a window without dialog keyboard handling ignores Enter on a focused button, and an access key that is used twice in a window only moves the focus. In these cases the input hooks report a click that did not happen.

### Which Controls Raise The Invoked Event

Measured with the test program on Windows 11:

| Control | Mouse | Space | Enter, access key | `BM_CLICK` |
| --- | --- | --- | --- | --- |
| Win32 `Button` with visual styles (Common Controls 6) | event | event | no event | event |
| Win32 `Button` without visual styles | no event | no event | no event | no event |
| WinForms `Button` with `FlatStyle.System` | event | no event | no event | no event |
| WinForms `Button` with any other `FlatStyle` | no event | no event | no event | no event |
| Custom-drawn control | no event | - | - | - |

Where the table says "no event", only the input hooks can report the click. A click that is sent by a program to a control without the event stays invisible to both ways.

### Auto

`Auto` installs both ways and merges them:

- As long as the button has never raised the invoked event, an input observation is reported at once. An invoked event that follows within `ConfirmationWindow` (250 ms by default) belongs to the same click and is dropped.
- After the first invoked event, an input observation is held back for up to `ConfirmationWindow`. If the event arrives, the click is reported with `Source = InvokedEvent`. If it does not, the click is reported with `Source = Mouse` or `Keyboard` once the time is over.
- An invoked event without a preceding input observation is reported at once.

A report with `Source = InvokedEvent` is therefore confirmed by the control. A report with `Mouse` or `Keyboard` is inferred from the input.

Use `InputHooks` when the callback has to start as early as possible: the hooks see the input before the target handles it. Use `InvokedEvent` when the target is known to raise the event and no desktop-wide input hook is wanted.

```csharp
var options = new ButtonListenerOptions
{
    Detection = ButtonClickDetection.InputHooks,
    SynchronizationContext = null,
    Ended = reason => Console.WriteLine(reason),
    ConfirmationWindow = TimeSpan.FromMilliseconds(250)
};

ButtonListener listener = ButtonListener.Start(button, onClick, options);
```

`ConfirmationWindow` is only used by `Auto`. With `TimeSpan.Zero` nothing is merged, and a click that both ways see is reported twice.

`listener.UsesInvokedEvent` and `listener.UsesInputHooks` show which ways are active. In `Auto`, one of them may be missing if Windows or security software refused the hook.

## Callback Thread

Callbacks never run on the hook thread, so a slow callback cannot delay the mouse or keyboard of the desktop.

- **Without a `SynchronizationContext`**: on thread pool threads. The callbacks of one listener run one after another in the order of the clicks, never in parallel. Different listeners do not wait for each other.
- **With a `SynchronizationContext`**: posted to that context in the same order.

```csharp
// inside a WinForms form
listener = EasyButtonListener.Listen(
    button,
    click => statusLabel.Text = "Clicked at " + click.Timestamp,
    context: SynchronizationContext.Current);
```

Exceptions thrown by a callback are not caught by the library.

## When The Listener Ends

| `ButtonListenerEndReason` | Meaning |
| --- | --- |
| `Disposed` | `Dispose` was called. |
| `TargetClosed` | The button no longer exists: its window was closed or the process ended. Checked every 250 ms. |
| `TargetMissing` | There was no such button when the listener was created. |
| `HookFailed` | None of the requested hooks could be installed. |

```csharp
ButtonListener listener = EasyButtonListener.Listen(
    window,
    "Save",
    click => Console.WriteLine("Clicked"),
    onEnded: reason => Console.WriteLine("Listener ended: " + reason));

if (!listener.IsListening) Console.WriteLine(listener.EndReason);
```

- `Listen` does not throw for a missing button. It returns a listener with `IsListening == false`.
- `onEnded` is called once, on the same thread rules as the click callback, after the clicks that were recognized before.
- After `TargetClosed` the listener has already released everything. Calling `Dispose` afterwards is allowed and does nothing.
- `Dispose` drops clicks that were not delivered yet. It does not wait for a callback that is running.

Any number of listeners can be active, also several on the same button. All of them share one hook thread and one pair of input hooks. Both are created with the first listener and removed with the last one.

## Reading State Before And After The Action

A typical use is to read something when the button is clicked, wait until the program has finished its work, and read again. The listener only supplies the moment; `Waiter` and the reading classes do the rest.

```csharp
using System;
using NGMemory.Easy;
using NGMemory.Listening;
using NGMemory.Remote;
using NGMemory.Waiting;

IntPtr window = RemoteWindows.Find("myapp", null, "Orders");
IntPtr list = RemoteWindows.Control(window, 1200);

ButtonListener listener = EasyButtonListener.Listen(window, "Add", click =>
{
    int before = RemoteListView.Count(list);

    WaitResult<int> finished = Waiter.ForValue(
        () => RemoteListView.Count(list),
        count => count != before,
        new WaitOptions { Timeout = TimeSpan.FromSeconds(10) });

    if (!finished.Succeeded) return;

    RemoteListContent after = RemoteListView.Read(list);

    Console.WriteLine(before + " -> " + after.Rows.Count + " rows, newest: " + after.Cell(after.Rows.Count - 1, 0));
}, ButtonClickDetection.InputHooks);
```

The callback starts shortly after the click, while the target is already handling it. A value read as "before" is only reliable if the action takes longer than that. For state that changes immediately, keep the last known value up to date outside the callback and use the callback only to compare.

Waiting inside the callback is fine when no `SynchronizationContext` is used: it blocks only the delivery of further clicks of this listener. With the context of a UI thread, the wait would block that thread; use the `Async` methods of `Waiter` there.

## Limits

- **Targets with higher rights**: Windows does not deliver the events or the input of a process that runs with a higher integrity level, for example a program started as administrator while the listening program is not. The listener cannot detect this: it is created without an error and reports no clicks. Run both programs with the same rights.
- **Desktop-wide hooks**: `Auto` and `InputHooks` observe all mouse and keyboard input of the desktop while at least one such listener exists. The input is never changed or blocked. Security software can refuse these hooks; then `UsesInputHooks` is `false`, or the listener ends with `HookFailed`.
- **Lost hooks**: Windows removes a low-level hook without notice if its thread does not answer in time, for example while the listening process is stopped in a debugger. Clicks are then only recognized through the invoked event until the listeners are created again.
- **Window handles** are not kept alive by the listener. If the target rebuilds its window, set a new listener on the new button.
- **`BM_CLICK` on an inactive dialog** can be ignored by the target itself. This is Windows behavior and independent of the listener.

## Building Blocks

`NGMemory.Hooks` contains the parts the listener is built from. They can be used on their own.

```csharp
using NGMemory.Hooks;

using (var thread = new HookThread())
using (var hook = new WinEventHook(thread, WinEventHook.ObjectInvoked, WinEventHook.ObjectInvoked, processId, 0, data => queue.Enqueue(data)))
{
    Console.WriteLine(hook.IsInstalled);
    Console.ReadLine();
}
```

- `HookThread`: background thread with a message loop. `Post(action)` and `Post(action, delay)` queue work for it, `Invoke(action)` runs work on it and waits. The thread uses physical screen coordinates.
- `WinEventHook`: `SetWinEventHook` for a range of events, optionally limited to a process and a thread (0 means all).
- `LowLevelMouseHook`, `LowLevelKeyboardHook`: observe the input of the desktop. They always pass the input on.

Handlers of the hooks run on the hook thread. They have to return quickly and must not send window messages to other processes; hand the data to another thread instead. Dispose the hooks before the thread.

## Test Program

`ButtonListenerTest` starts itself a second time as the "foreign program" (a WinForms window and two Win32 dialogs, with and without visual styles), sets listeners in all three detection modes, and triggers clicks with `BM_CLICK`, `RemoteButton.Click`, and simulated mouse and keyboard input. It also checks removal, callback threads, repeated set and remove, a closing window, and an ending process.

```powershell
dotnet build NGMemory.sln
ButtonListenerTest\bin\Debug\ButtonListenerTest.exe
ButtonListenerTest\bin\Debug\ButtonListenerTest.exe input
```

Without an argument the test leaves out everything that moves the mouse or presses keys. `input` adds these cases; do not use the machine while they run, because the simulated input goes to whatever is under the pointer or has the focus. The exit code is the number of unexpected results. Rows marked `known limit` show clicks that happened in the target and cannot be recognized, as described above.
