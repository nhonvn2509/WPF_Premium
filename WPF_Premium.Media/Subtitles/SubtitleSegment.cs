using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace WPF_Premium.Subtitles;

/// <summary>
/// Đại diện cho một đoạn phụ đề kèm mốc thời gian.
/// </summary>
public sealed record SubtitleSegment(
    int Index,
    TimeSpan Start,
    TimeSpan End,
    string Text,
    string? DetectedLanguage = null)
{
    public string? VietnameseText { get; init; }

    public string TimeRangeDisplay => $"{FormatShort(Start)} → {FormatShort(End)}";

    private static string FormatShort(TimeSpan t) =>
        t.TotalHours >= 1 ? t.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture) : t.ToString(@"mm\:ss", CultureInfo.InvariantCulture);

    public static string ToSrt(IEnumerable<SubtitleSegment> segments)
    {
        var sb = new StringBuilder();
        var i = 1;
        foreach (var seg in segments)
        {
            if (string.IsNullOrWhiteSpace(seg.Text))
            {
                continue;
            }

            sb.AppendLine(i.ToString(CultureInfo.InvariantCulture));
            sb.Append(FormatSrtTime(seg.Start));
            sb.Append(" --> ");
            sb.AppendLine(FormatSrtTime(seg.End));
            sb.AppendLine(seg.Text.Trim());
            sb.AppendLine();
            i++;
        }

        return sb.ToString();
    }

    public static IReadOnlyList<SubtitleSegment> ParseSrt(string srtContent)
    {
        if (string.IsNullOrWhiteSpace(srtContent))
        {
            return [];
        }

        var blocks = Regex.Split(srtContent.Trim(), @"\r?\n\r?\n+");
        var list = new List<SubtitleSegment>(blocks.Length);
        var idx = 1;

        foreach (var block in blocks)
        {
            var lines = block.Split(["\r\n", "\n"], StringSplitOptions.None);
            if (lines.Length < 2)
            {
                continue;
            }

            var timeLineIndex = lines[0].Contains("-->", StringComparison.Ordinal) ? 0 : 1;
            if (timeLineIndex >= lines.Length || !lines[timeLineIndex].Contains("-->", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = lines[timeLineIndex].Split("-->", StringSplitOptions.TrimEntries);
            if (parts.Length != 2 ||
                !TryParseSrtTime(parts[0], out var start) ||
                !TryParseSrtTime(parts[1], out var end))
            {
                continue;
            }

            var text = string.Join(Environment.NewLine, lines.Skip(timeLineIndex + 1)).Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            list.Add(new SubtitleSegment(idx++, start, end, text));
        }

        return list;
    }

    private static string FormatSrtTime(TimeSpan t)
    {
        if (t < TimeSpan.Zero)
        {
            t = TimeSpan.Zero;
        }

        return $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00},{t.Milliseconds:000}";
    }

    private static bool TryParseSrtTime(string raw, out TimeSpan result)
    {
        var normalized = raw.Trim().Replace(',', '.');
        return TimeSpan.TryParseExact(
            normalized,
            [@"hh\:mm\:ss\.fff", @"h\:mm\:ss\.fff", @"hh\:mm\:ss\.ff", @"hh\:mm\:ss"],
            CultureInfo.InvariantCulture,
            out result);
    }
}
