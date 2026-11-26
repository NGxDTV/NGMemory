using System;
using NGMemory.Hooks;

namespace NGMemory.Listening
{
    internal sealed class ButtonWatch
    {
        private const int VK_RETURN = 0x0D;
        private const int VK_SPACE = 0x20;

        private readonly ButtonClickArbiter arbiter;
        private readonly ButtonClickDetection detection;
        private WinEventHook invoked;
        private bool pressed;
        private bool spaceHeld;

        internal ButtonWatch(IntPtr button, uint processId, ButtonListenerOptions options, Action<ButtonClick> report, Action closed)
        {
            Button = button;
            ProcessId = processId;
            Closed = closed;
            detection = options.Detection;
            arbiter = new ButtonClickArbiter(button, options.ConfirmationWindow, report);
        }

        internal IntPtr Button { get; }

        internal uint ProcessId { get; }

        internal Action Closed { get; }

        internal bool WantsEvent => detection != ButtonClickDetection.InputHooks;

        internal bool WantsInput => detection != ButtonClickDetection.InvokedEvent;

        internal bool UsesEvent => invoked != null;

        internal bool UsesInput { get; private set; }

        internal bool HookEvent(HookThread thread)
        {
            var hook = new WinEventHook(thread, WinEventHook.ObjectInvoked, WinEventHook.ObjectInvoked, (int)ProcessId, 0, OnEvent);

            if (hook.IsInstalled) invoked = hook;

            return UsesEvent;
        }

        internal void Bind(HookThread thread, bool usesInput)
        {
            UsesInput = usesInput;
            arbiter.Bind(thread, UsesEvent && usesInput);
        }

        internal void Unhook()
        {
            if (invoked != null) invoked.Dispose();

            invoked = null;
            UsesInput = false;
            arbiter.Flush();
        }

        internal void MouseDown(IntPtr hit)
        {
            pressed = ButtonProbe.Covers(Button, hit) && ButtonProbe.IsUsable(Button);
        }

        internal void MouseUp(IntPtr hit, uint time)
        {
            bool clicked = pressed && ButtonProbe.Covers(Button, hit) && ButtonProbe.IsUsable(Button);

            pressed = false;

            if (clicked) arbiter.Input(ButtonClickSource.Mouse, time);
        }

        internal void Key(LowLevelKeyboardData key)
        {
            if (key.VirtualKey == VK_SPACE)
            {
                Space(key);

                return;
            }

            if (key.IsKeyUp) return;

            bool enter = key.VirtualKey == VK_RETURN && !key.IsAltDown && Focused() && ButtonProbe.ClicksOnEnter(Button);
            bool accessKey = key.IsAltDown && ButtonProbe.HasAccessKey(Button, key.VirtualKey) && ButtonProbe.IsUsable(Button);

            if (enter || accessKey) arbiter.Input(ButtonClickSource.Keyboard, key.Time);
        }

        private void Space(LowLevelKeyboardData key)
        {
            bool held = spaceHeld;

            spaceHeld = !key.IsKeyUp && !key.IsAltDown && Focused();

            if (key.IsKeyUp && held && Focused()) arbiter.Input(ButtonClickSource.Keyboard, key.Time);
        }

        private bool Focused()
        {
            return ButtonProbe.HasFocus(Button) && ButtonProbe.IsUsable(Button);
        }

        private void OnEvent(WinEventData data)
        {
            if (data.Window == Button) arbiter.Invoked(data.Time);
        }
    }
}
