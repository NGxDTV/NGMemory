using System;

namespace NGMemory.Hooks
{
    internal static class HookClock
    {
        internal static DateTimeOffset ToTimestamp(uint tick)
        {
            int age = unchecked((int)(HookNative.GetTickCount() - tick));

            return DateTimeOffset.Now.AddMilliseconds(-Math.Max(0, age));
        }
    }
}
