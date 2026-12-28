using System.Text;

namespace WPF_Premium.Controls;

internal static class TranslationTextHelper
{
    private static readonly char[] ChunkBreakCharacters = ['\n', '.', '!', '?', '。', '！', '？', ' ', '，', ','];

    public static List<string> SplitIntoChunks(string text, int maxLength)
    {
        var chunks = new List<string>();
        var offset = 0;
        while (offset < text.Length)
        {
            var length = Math.Min(maxLength, text.Length - offset);
            if (offset + length < text.Length)
            {
                var breakAt = text.LastIndexOfAny(ChunkBreakCharacters, offset + length - 1, length);
                if (breakAt > offset + maxLength / 2)
                    length = breakAt - offset + 1;
            }

            var chunk = text.Substring(offset, length).Trim();
            if (chunk.Length > 0)
                chunks.Add(chunk);
            offset += length;
        }
        return chunks;
    }

    public static bool ContainsChinese(string text) => text.EnumerateRunes().Any(rune =>
        rune.Value is >= 0x3400 and <= 0x4DBF
            or >= 0x4E00 and <= 0x9FFF
            or >= 0xF900 and <= 0xFAFF
            or >= 0x20000 and <= 0x2FA1F);
}