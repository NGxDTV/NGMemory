using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using NGMemory.Easy;
using NGMemory.Remote;

namespace ButtonListenerTest
{
    internal static class InputSimulator
    {
        internal const ushort Enter = 0x0D;
        internal const ushort Space = 0x20;

        private const ushort Alt = 0x12;
        private const int MouseType = 0;
        private const int KeyType = 1;
        private const uint MoveAbsolute = 0x0001 | 0x4000 | 0x8000;
        private const uint LeftDown = 0x0002;
        private const uint LeftUp = 0x0004;
        private const uint KeyUp = 0x0002;
        private const int Pause = 60;

        internal static bool Enabled { get; set; } = true;

        internal static bool Click(IntPtr control)
        {
            return Borrow(control, false, () => Press(control, Center(control), Center(control)));
        }

        internal static bool ClickAt(IntPtr control, IntPtr expectedHit)
        {
            return Borrow(control, false, () => Press(expectedHit, Center(control), Center(control)));
        }

        internal static bool PressAndReleaseOutside(IntPtr control)
        {
            Rectangle root = RemoteWindows.Bounds(Root(control));

            return Borrow(control, false, () => Press(control, Center(control), new Point(root.Left + root.Width / 2, root.Top + 12)));
        }

        internal static bool Key(IntPtr focused, ushort virtualKey)
        {
            return Borrow(focused, true, () => HasFocus(focused) && Send(KeyStroke(virtualKey, false), KeyStroke(virtualKey, true)));
        }

        internal static bool AccessKey(IntPtr control, ushort virtualKey)
        {
            return Borrow(control, true, () => Send(KeyStroke(Alt, false), KeyStroke(virtualKey, false), KeyStroke(virtualKey, true), KeyStroke(Alt, true)));
        }

        internal static bool HasFocus(IntPtr control)
        {
            var info = new TestNative.GuiThreadInfo { Size = Marshal.SizeOf(typeof(TestNative.GuiThreadInfo)) };

            return TestNative.GetGUIThreadInfo(0, ref info) && info.Focus == control;
        }

        private static bool Borrow(IntPtr control, bool needsForeground, Func<bool> input)
        {
            if (!Enabled) return false;

            IntPtr previous = TestNative.GetForegroundWindow();
            IntPtr root = Root(control);

            try
            {
                if (!needsForeground) return input();

                bool foreground = EasyWindow.ForceForeground(root);

                Thread.Sleep(Pause);

                return foreground && TestNative.GetForegroundWindow() == root && input();
            }
            finally
            {
                Thread.Sleep(Pause);

                if (previous != IntPtr.Zero && previous != root) EasyWindow.ForceForeground(previous);
            }
        }

        private static IntPtr Root(IntPtr control)
        {
            return TestNative.GetAncestor(control, TestNative.GA_ROOT);
        }

        private static bool Press(IntPtr expectedHit, Point press, Point release)
        {
            TestNative.Point previous;

            if (TestNative.WindowFromPoint(new TestNative.Point { X = press.X, Y = press.Y }) != expectedHit) return false;

            TestNative.GetCursorPos(out previous);
            Send(Move(press), MouseButton(LeftDown), Move(release), MouseButton(LeftUp));
            Thread.Sleep(Pause);
            Send(Move(new Point(previous.X, previous.Y)));

            return true;
        }

        private static Point Center(IntPtr control)
        {
            Rectangle bounds = RemoteWindows.Bounds(control);

            return new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        }

        private static TestNative.Input Move(Point point)
        {
            Rectangle screen = SystemInformation.VirtualScreen;
            var input = new TestNative.Input { Type = MouseType };

            input.Data.Mouse.X = (int)Math.Ceiling((point.X - screen.Left) * 65536.0 / screen.Width);
            input.Data.Mouse.Y = (int)Math.Ceiling((point.Y - screen.Top) * 65536.0 / screen.Height);
            input.Data.Mouse.Flags = MoveAbsolute;

            return input;
        }

        private static TestNative.Input MouseButton(uint flags)
        {
            var input = new TestNative.Input { Type = MouseType };

            input.Data.Mouse.Flags = flags;

            return input;
        }

        private static TestNative.Input KeyStroke(ushort virtualKey, bool up)
        {
            var input = new TestNative.Input { Type = KeyType };

            input.Data.Key.VirtualKey = virtualKey;
            input.Data.Key.Flags = up ? KeyUp : 0;

            return input;
        }

        private static bool Send(params TestNative.Input[] inputs)
        {
            return TestNative.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(TestNative.Input))) == inputs.Length;
        }
    }
}
