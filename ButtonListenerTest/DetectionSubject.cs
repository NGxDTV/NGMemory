using System;

namespace ButtonListenerTest
{
    internal sealed class DetectionSubject
    {
        internal DetectionSubject(string name, IntPtr button, Func<int> count, ushort accessKey, string[] expected)
        {
            Name = name;
            Button = button;
            Count = count;
            AccessKey = accessKey;
            Expected = expected;
        }

        internal string Name { get; }

        internal IntPtr Button { get; }

        internal Func<int> Count { get; }

        internal ushort AccessKey { get; }

        internal string[] Expected { get; }
    }
}
