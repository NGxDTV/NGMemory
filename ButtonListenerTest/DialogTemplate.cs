using System.IO;

namespace ButtonListenerTest
{
    internal sealed class DialogTemplate
    {
        internal const ushort ButtonClass = 0x0080;
        internal const ushort EditClass = 0x0081;

        private const uint DS_SETFONT = 0x0040;
        private const uint DS_MODALFRAME = 0x0080;
        private const uint WS_POPUP = 0x80000000;
        private const uint WS_VISIBLE = 0x10000000;
        private const uint WS_CAPTION = 0x00C00000;
        private const uint WS_SYSMENU = 0x00080000;
        private const uint WS_CHILD = 0x40000000;

        private readonly MemoryStream stream = new MemoryStream();
        private readonly BinaryWriter writer;

        internal DialogTemplate(string title, short width, short height, ushort itemCount)
        {
            writer = new BinaryWriter(stream);
            writer.Write(WS_POPUP | WS_VISIBLE | WS_CAPTION | WS_SYSMENU | DS_MODALFRAME | DS_SETFONT);
            writer.Write(0u);
            writer.Write(itemCount);
            writer.Write((short)0);
            writer.Write((short)0);
            writer.Write(width);
            writer.Write(height);
            writer.Write((ushort)0);
            writer.Write((ushort)0);
            Text(title);
            writer.Write((ushort)8);
            Text("MS Shell Dlg");
        }

        internal DialogTemplate Item(ushort windowClass, uint style, ushort id, string text, short x, short y, short width, short height)
        {
            while (stream.Position % 4 != 0) writer.Write((byte)0);

            writer.Write(style | WS_CHILD | WS_VISIBLE);
            writer.Write(0u);
            writer.Write(x);
            writer.Write(y);
            writer.Write(width);
            writer.Write(height);
            writer.Write(id);
            writer.Write((ushort)0xFFFF);
            writer.Write(windowClass);
            Text(text);
            writer.Write((ushort)0);

            return this;
        }

        internal byte[] ToArray()
        {
            writer.Flush();

            return stream.ToArray();
        }

        private void Text(string text)
        {
            foreach (char character in text) writer.Write((ushort)character);

            writer.Write((ushort)0);
        }
    }
}
