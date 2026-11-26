using System.Text;

namespace NGMemory.Listening
{
    internal static class ButtonCaption
    {
        private const char Marker = '&';

        internal static string Plain(string caption)
        {
            string text = caption ?? string.Empty;
            var plain = new StringBuilder(text.Length);

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != Marker)
                {
                    plain.Append(text[i]);

                    continue;
                }

                if (i + 1 < text.Length && text[i + 1] == Marker) plain.Append(text[++i]);
            }

            return plain.ToString().Trim();
        }

        internal static char AccessKey(string caption)
        {
            string text = caption ?? string.Empty;

            for (int i = 0; i + 1 < text.Length; i++)
            {
                if (text[i] != Marker) continue;

                if (text[i + 1] != Marker) return char.ToUpperInvariant(text[i + 1]);

                i++;
            }

            return '\0';
        }
    }
}
