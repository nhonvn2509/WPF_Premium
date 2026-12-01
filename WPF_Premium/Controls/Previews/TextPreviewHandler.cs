using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;

namespace WPF_Premium.Controls.Previews;

internal sealed class TextPreviewHandler : IFilePreviewHandler
{
    private const int MaxTextPreviewCharacters = 1_000_000;
    private const int MaxArchivePreviewEntries = 10_000;
    private const long MaxJsonPreviewBytes = 8 * 1024 * 1024;

    public bool CanHandle(PreviewContext context) => true;

    public IPreviewSession CreateSession(PreviewContext context, IPreviewHost host)
    {
        host.SetToolbarMode(PreviewToolbarMode.Text);
        var viewer = new NotepadTextViewer();
        AutomationProperties.SetAutomationId(viewer, "PreviewTextContent");
        var session = new TextPreviewSession(context.FilePath, context.Extension, viewer);
        session.Refresh(includeReadableStrings: false, includeHexAscii: false);
        return session;
    }

    internal sealed class TextPreviewSession(string filePath, string extension, NotepadTextViewer viewer) : IPreviewSession
    {
        public FrameworkElement View => viewer;

        public void Refresh(bool includeReadableStrings, bool includeHexAscii)
        {
            var content = BuildContent(filePath, extension, includeReadableStrings, includeHexAscii);
            var encodingLabel = includeHexAscii ? "Hex / ASCII" : includeReadableStrings ? "Readable Strings" : null;
            viewer.SetContent(content, filePath, includeHexAscii || includeReadableStrings ? ".txt" : extension, encodingLabel);
        }

        public void Dispose() { }
    }

    private static string BuildContent(string path, string ext, bool includeReadableStrings, bool includeHexAscii)
    {
        if (includeReadableStrings || includeHexAscii)
        {
            return ReadBinaryPreview(path, ext, includeReadableStrings, includeHexAscii);
        }

        return ext switch
        {
            ".lrf" => "Tệp sách LRF (Sony Broadband eBook). Định dạng nhị phân này chưa có bộ giải mã nội dung tích hợp; bạn vẫn có thể mở bằng ứng dụng mặc định.",
            ".djvu" or ".djv" => "Tài liệu DjVu nhiều trang. Bộ kết xuất DjVu chưa được tích hợp trên máy này; hãy mở bằng ứng dụng mặc định.",
            ".doc" or ".xls" or ".ppt" => ReadLegacyOffice(path, ext),
            ".eml" => ReadEml(path),
            ".json" or ".geojson" or ".har" => ReadJsonPreview(path),
            ".ndjson" or ".jsonl" => ReadNdjsonPreview(path),
            ".ipynb" => ReadNotebookPreview(path),
            ".xml" or ".hdr" or ".config" or ".xaml" or ".csproj" or ".vbproj" or ".fsproj"
                or ".props" or ".targets" or ".nuspec" or ".plist" or ".kml" or ".gpx"
                or ".rss" or ".atom" or ".xsd" or ".xslt" or ".wsdl" => ReadXmlPreview(path),
            ".ics" => ReadIcsPreview(path),
            ".vcf" => ReadVcfPreview(path),
            ".url" => ReadUrlShortcutPreview(path),
            ".exe" or ".dll" or ".sys" or ".ocx" => ReadExecutablePreview(path, ext),
            ".sqlite" or ".sqlite3" or ".db" or ".db3" => ReadSqlitePreview(path, ext),
            ".pcap" or ".cap" => ReadPcapSummary(path),
            ".pcapng" => ReadPcapNgSummary(path),
            ".zip" => ReadZipArchive(path),
            _ => ReadNotepadTextPreview(path)
        };
    }

    private static string ReadZipArchive(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        var content = new StringBuilder();
        var count = 0;
        var truncated = false;
        foreach (var entry in archive.Entries)
        {
            if (count++ >= MaxArchivePreviewEntries) { truncated = true; break; }
            if (content.Length > 0) content.AppendLine();
            content.Append(entry.FullName).Append("    ").Append(FormatSize(entry.Length));
        }
        return truncated ? content.AppendLine().Append("… [đã giới hạn 10.000 mục]").ToString() : content.ToString();
    }

    private static string ReadJsonPreview(string path)
    {
        if (new FileInfo(path).Length > MaxJsonPreviewBytes)
            return "Tệp JSON quá lớn để xem trước (giới hạn 8 MB). Hãy mở bằng ứng dụng mặc định.";
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            return LimitPreview(JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true }), MaxTextPreviewCharacters, "JSON");
        }
        catch
        {
            return ReadNotepadTextPreview(path);
        }
    }

    private static string ReadNdjsonPreview(string path)
    {
        var sb = new StringBuilder();
        var lineNumber = 0;
        var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            lineNumber++;
            if (lineNumber > 500 || sb.Length >= MaxTextPreviewCharacters)
            {
                sb.AppendLine($"… [đã giới hạn hiển thị {lineNumber - 1:N0} bản ghi NDJSON đầu tiên]");
                break;
            }
            sb.AppendLine($"--- Bản ghi #{lineNumber} ---");
            try
            {
                using var doc = JsonDocument.Parse(line);
                sb.AppendLine(JsonSerializer.Serialize(doc, jsonOptions));
            }
            catch
            {
                sb.AppendLine(line);
            }
        }
        return sb.Length == 0 ? ReadNotepadTextPreview(path) : LimitPreview(sb.ToString(), MaxTextPreviewCharacters, "NDJSON");
    }

    private static string ReadNotebookPreview(string path)
    {
        try
        {
            if (new FileInfo(path).Length > MaxJsonPreviewBytes)
                return "Tệp Jupyter Notebook quá lớn để xem trước (giới hạn 8 MB).";
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (!doc.RootElement.TryGetProperty("cells", out var cells) || cells.ValueKind != JsonValueKind.Array)
                return ReadJsonPreview(path);

            var sb = new StringBuilder();
            sb.AppendLine($"=== JUPYTER NOTEBOOK ({cells.GetArrayLength()} cells) ===");
            var idx = 0;
            foreach (var cell in cells.EnumerateArray())
            {
                idx++;
                var cellType = cell.TryGetProperty("cell_type", out var ct) ? ct.GetString() : "unknown";
                sb.AppendLine();
                sb.AppendLine($"[{idx}] {cellType?.ToUpperInvariant()}");
                sb.AppendLine(new string('-', 40));
                if (cell.TryGetProperty("source", out var source))
                {
                    if (source.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var part in source.EnumerateArray()) sb.Append(part.GetString());
                        sb.AppendLine();
                    }
                    else if (source.ValueKind == JsonValueKind.String)
                    {
                        sb.AppendLine(source.GetString());
                    }
                }
            }
            return LimitPreview(sb.ToString(), MaxTextPreviewCharacters, "Notebook");
        }
        catch
        {
            return ReadNotepadTextPreview(path);
        }
    }

    private static string ReadIcsPreview(string path)
    {
        var raw = ReadNotepadTextPreview(path);
        var sb = new StringBuilder("=== LỊCH HẸN (.ICS) ===\r\n");
        var count = 0;
        foreach (var line in raw.Split(["\r\n", "\n"], StringSplitOptions.None))
        {
            if (line.StartsWith("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                count++;
                sb.AppendLine($"\r\n• Sự kiện #{count}");
            }
            else if (line.StartsWith("SUMMARY:", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine($"  Tiêu đề: {line[8..]}");
            else if (line.StartsWith("DTSTART", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine($"  Bắt đầu: {line[(line.IndexOf(':') + 1)..]}");
            else if (line.StartsWith("DTEND", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine($"  Kết thúc: {line[(line.IndexOf(':') + 1)..]}");
            else if (line.StartsWith("LOCATION:", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine($"  Địa điểm: {line[9..]}");
        }
        if (count == 0) return raw;
        sb.AppendLine("\r\n--- Nội dung gốc ---\r\n").Append(raw);
        return LimitPreview(sb.ToString(), MaxTextPreviewCharacters, "ICS");
    }

    private static string ReadVcfPreview(string path)
    {
        var raw = ReadNotepadTextPreview(path);
        var sb = new StringBuilder("=== DANH BẠ (.VCF) ===\r\n");
        var count = 0;
        foreach (var line in raw.Split(["\r\n", "\n"], StringSplitOptions.None))
        {
            if (line.StartsWith("BEGIN:VCARD", StringComparison.OrdinalIgnoreCase))
            {
                count++;
                sb.AppendLine($"\r\n• Liên hệ #{count}");
            }
            else if (line.StartsWith("FN:", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine($"  Tên: {line[3..]}");
            else if (line.StartsWith("TEL", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                sb.AppendLine($"  Điện thoại: {line[(line.IndexOf(':') + 1)..]}");
            else if (line.StartsWith("EMAIL", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                sb.AppendLine($"  Email: {line[(line.IndexOf(':') + 1)..]}");
            else if (line.StartsWith("ORG:", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine($"  Tổ chức: {line[4..]}");
        }
        if (count == 0) return raw;
        sb.AppendLine("\r\n--- Nội dung gốc ---\r\n").Append(raw);
        return LimitPreview(sb.ToString(), MaxTextPreviewCharacters, "VCF");
    }

    private static string ReadUrlShortcutPreview(string path)
    {
        var raw = ReadNotepadTextPreview(path);
        var urlLine = raw.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(l => l.StartsWith("URL=", StringComparison.OrdinalIgnoreCase));
        return urlLine is not null
            ? $"=== LIÊN KẾT INTERNET (.URL) ===\r\nĐích: {urlLine[4..]}\r\n\r\n{raw}"
            : raw;
    }

    private static string ReadExecutablePreview(string path, string ext)
    {
        var sb = new StringBuilder();
        var fileInfo = new FileInfo(path);
        sb.AppendLine($"=== TỆP THỰC THI / THƯ VIỆN ({ext.TrimStart('.').ToUpperInvariant()}) ===");
        sb.AppendLine($"Tên tệp: {fileInfo.Name}");
        sb.AppendLine($"Kích thước: {FormatSize(fileInfo.Length)} ({fileInfo.Length:N0} bytes)");
        try
        {
            var fvi = FileVersionInfo.GetVersionInfo(path);
            if (!string.IsNullOrWhiteSpace(fvi.ProductName)) sb.AppendLine($"Sản phẩm: {fvi.ProductName}");
            if (!string.IsNullOrWhiteSpace(fvi.FileDescription)) sb.AppendLine($"Mô tả: {fvi.FileDescription}");
            if (!string.IsNullOrWhiteSpace(fvi.FileVersion)) sb.AppendLine($"Phiên bản tệp: {fvi.FileVersion}");
            if (!string.IsNullOrWhiteSpace(fvi.CompanyName)) sb.AppendLine($"Nhà phát hành: {fvi.CompanyName}");

            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var pe = new PEReader(fs);
            var headers = pe.PEHeaders;
            if (headers.CoffHeader is { } coff)
            {
                sb.AppendLine($"Kiến trúc CPU: {coff.Machine}");
                sb.AppendLine($"Loại .NET (Managed): {(pe.HasMetadata ? "Có" : "Không (Native)")}");
                if (headers.PEHeader is { } peh)
                {
                    sb.AppendLine($"Subsystem: {peh.Subsystem}");
                }
            }
        }
        catch
        {
        }
        sb.AppendLine();
        sb.Append(ReadBinaryPreview(path, ext, includeReadableStrings: true, includeHexAscii: true));
        return sb.ToString();
    }

    private static string ReadSqlitePreview(string path, string ext)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            Span<byte> header = stackalloc byte[100];
            if (fs.Read(header) >= 100 && Encoding.ASCII.GetString(header[..15]) == "SQLite format 3")
            {
                int pageSize = (header[16] << 8) | header[17];
                if (pageSize == 1) pageSize = 65536;
                uint textEnc = (uint)((header[56] << 24) | (header[57] << 16) | (header[58] << 8) | header[59]);
                var encName = textEnc switch { 1 => "UTF-8", 2 => "UTF-16le", 3 => "UTF-16be", _ => textEnc.ToString() };
                var sb = new StringBuilder();
                sb.AppendLine("=== CƠ SỞ DỮ LIỆU SQLITE 3 ===");
                sb.AppendLine($"Kích thước trang: {pageSize:N0} bytes · Mã hóa: {encName}");
                sb.AppendLine();
                sb.Append(ReadBinaryPreview(path, ext, includeReadableStrings: true, includeHexAscii: true));
                return sb.ToString();
            }
        }
        catch
        {
        }
        return ReadNotepadTextPreview(path);
    }

    private static string ReadPcapNgSummary(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var br = new BinaryReader(fs);
            if (fs.Length < 12) return ReadNotepadTextPreview(path);
            var blockType = br.ReadUInt32();
            if (blockType != 0x0A0D0D0A) return ReadNotepadTextPreview(path);
            var totalLen = br.ReadUInt32();
            var bom = br.ReadUInt32();
            var sb = new StringBuilder();
            sb.AppendLine($"=== PHÂN TÍCH GÓI TIN PCAPNG (Section Header Len={totalLen}, BOM=0x{bom:X8}) ===");
            sb.AppendLine($"Kích thước tệp: {FormatSize(fs.Length)} ({fs.Length:N0} bytes)");
            sb.AppendLine();
            sb.Append(ReadBinaryPreview(path, ".pcapng", includeReadableStrings: true, includeHexAscii: true));
            return sb.ToString();
        }
        catch
        {
            return ReadNotepadTextPreview(path);
        }
    }

    private static string ReadXmlPreview(string path)
    {
        var raw = ReadNotepadTextPreview(path);
        try
        {
            var xdoc = System.Xml.Linq.XDocument.Parse(raw);
            return LimitPreview(xdoc.ToString(), MaxTextPreviewCharacters, "XML");
        }
        catch
        {
            return raw;
        }
    }

    private static string ReadPcapSummary(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var br = new BinaryReader(fs);
            if (fs.Length < 24) return ReadNotepadTextPreview(path);
            var magic = br.ReadUInt32();
            bool littleEndian = magic is 0xA1B2C3D4 or 0xA1B23C4D;
            bool bigEndian = magic is 0xD4C3B2A1 or 0x4D3CB2A1;
            if (!littleEndian && !bigEndian) return ReadNotepadTextPreview(path);

            ushort ReadU16() { var b = br.ReadBytes(2); return littleEndian ? BitConverter.ToUInt16(b) : (ushort)((b[0] << 8) | b[1]); }
            uint ReadU32() { var b = br.ReadBytes(4); return littleEndian ? BitConverter.ToUInt32(b) : (uint)((b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3]); }

            var vMaj = ReadU16();
            var vMin = ReadU16();
            _ = ReadU32(); // thiszone
            _ = ReadU32(); // sigfigs
            var snapLen = ReadU32();
            var linkType = ReadU32();

            var sb = new StringBuilder();
            sb.AppendLine($"=== PHÂN TÍCH GÓI TIN PCAP (v{vMaj}.{vMin}, LinkType={linkType}, SnapLen={snapLen}) ===");
            sb.AppendLine($"{"#",-5} {"Thời gian (UTC)",-20} {"Độ dài",7}  {"Nguồn",-22} {"Đích",-22} {"Giao thức"}");
            sb.AppendLine(new string('-', 92));

            int idx = 0;
            while (fs.Position + 16 <= fs.Length && idx < 500)
            {
                var tsSec = ReadU32();
                var tsUsec = ReadU32();
                var inclLen = ReadU32();
                var origLen = ReadU32();
                if (inclLen > 262144 || fs.Position + inclLen > fs.Length) break;
                var pkt = br.ReadBytes((int)inclLen);
                idx++;
                var time = DateTimeOffset.FromUnixTimeSeconds(tsSec).UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss");
                string src = "-", dst = "-", proto = $"L2({linkType})";
                if (linkType == 1 && pkt.Length >= 34 && pkt[12] == 0x08 && pkt[13] == 0x00)
                {
                    int ihl = (pkt[14] & 0x0F) * 4;
                    byte p = pkt[23];
                    proto = p switch { 6 => "TCP", 17 => "UDP", 1 => "ICMP", _ => $"IP({p})" };
                    src = $"{pkt[26]}.{pkt[27]}.{pkt[28]}.{pkt[29]}";
                    dst = $"{pkt[30]}.{pkt[31]}.{pkt[32]}.{pkt[33]}";
                    if ((p == 6 || p == 17) && pkt.Length >= 14 + ihl + 4)
                    {
                        int sp = (pkt[14 + ihl] << 8) | pkt[14 + ihl + 1];
                        int dp = (pkt[14 + ihl + 2] << 8) | pkt[14 + ihl + 3];
                        src += $":{sp}";
                        dst += $":{dp}";
                    }
                }
                sb.AppendLine($"{idx,-5} {time,-20} {origLen,7}  {src,-22} {dst,-22} {proto}");
            }
            sb.AppendLine(new string('-', 92));
            sb.AppendLine($"Tổng số gói đã đọc: {idx:N0}");
            return sb.ToString();
        }
        catch
        {
            return ReadNotepadTextPreview(path);
        }
    }

    private static string ReadNotepadTextPreview(string path)
    {
        string text;
        try
        {
            text = ReadTextPreview(path, DetectEncoding(path));
        }
        catch (DecoderFallbackException)
        {
            text = ReadTextPreview(path, Encoding.Latin1);
        }
        return text.Contains('\0') ? text.Replace('\0', ' ') : text;
    }

    private static string ReadBinaryPreview(string path, string ext, bool includeReadableStrings, bool includeHexAscii)
    {
        const int maxDumpBytes = 32 * 1024;
        var fileInfo = new FileInfo(path);
        using var stream = File.OpenRead(path);
        var toRead = (int)Math.Min(maxDumpBytes, fileInfo.Length);
        var bytes = new byte[toRead];
        var read = stream.Read(bytes, 0, toRead);

        var sb = new StringBuilder();
        var description = ext switch
        {
            ".gpsidt" => "Gói dữ liệu định danh / tọa độ VSAT (.GPSIDT)",
            ".a_voc" => "Dữ liệu thoại / âm thanh thô (.A_VOC)",
            ".unk" => "Tệp dữ liệu nhị phân chưa xác định (.UNK)",
            ".x3" => "Tệp dữ liệu phiên (.X3)",
            ".777" => "Tệp dữ liệu phiên (.777)",
            _ => $"Tệp dữ liệu ({ext.ToUpperInvariant()})"
        };

        sb.AppendLine($"Định dạng: {description}");
        sb.AppendLine($"Kích thước: {FormatSize(fileInfo.Length)} ({fileInfo.Length:N0} bytes)");

        if (includeReadableStrings)
        {
            var strings = ExtractPrintableStrings(bytes.AsSpan(0, read));
            sb.AppendLine();
            if (strings.Count > 0)
            {
                sb.AppendLine("Chuỗi ký tự đọc được:");
                foreach (var s in strings.Take(40)) sb.AppendLine($"  • {s}");
            }
            else
            {
                sb.AppendLine("Chuỗi ký tự đọc được: (không có)");
            }
        }

        if (includeHexAscii)
        {
            sb.AppendLine();
            sb.AppendLine("Nội dung Hex / ASCII:");
            for (var offset = 0; offset < read; offset += 16)
            {
                sb.Append($"{offset:X8}  ");
                for (var i = 0; i < 16; i++)
                {
                    sb.Append(offset + i < read ? $"{bytes[offset + i]:X2} " : "   ");
                    if (i == 7) sb.Append(' ');
                }
                sb.Append(" |");
                for (var i = 0; i < 16 && offset + i < read; i++)
                {
                    var b = bytes[offset + i];
                    sb.Append(b is >= 32 and <= 126 ? (char)b : '.');
                }
                sb.AppendLine("|");
            }
            if (fileInfo.Length > maxDumpBytes)
                sb.AppendLine().Append($"… [đã giới hạn hiển thị {maxDumpBytes:N0} bytes đầu]");
        }

        return sb.ToString();
    }

    private static List<string> ExtractPrintableStrings(ReadOnlySpan<byte> bytes)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        foreach (var b in bytes)
        {
            if (b is >= 32 and <= 126) current.Append((char)b);
            else
            {
                if (current.Length >= 4) result.Add(current.ToString());
                current.Clear();
            }
        }
        if (current.Length >= 4) result.Add(current.ToString());
        return result;
    }

    private static string ReadTextPreview(string path, Encoding encoding)
    {
        using var reader = new StreamReader(path, encoding, detectEncodingFromByteOrderMarks: true);
        var buffer = new char[8192];
        var content = new StringBuilder();
        while (content.Length < MaxTextPreviewCharacters)
        {
            var read = reader.ReadBlock(buffer, 0, Math.Min(buffer.Length, MaxTextPreviewCharacters - content.Length));
            if (read == 0) break;
            content.Append(buffer, 0, read);
        }
        return content.Length == MaxTextPreviewCharacters && reader.Read() != -1
            ? content.Append($"{Environment.NewLine}{Environment.NewLine}… [đã giới hạn phần xem trước văn bản ở {MaxTextPreviewCharacters:N0} ký tự]").ToString()
            : content.ToString();
    }

    private static string LimitPreview(string content, int limit, string kind) =>
        content.Length <= limit ? content : content[..limit] + $"{Environment.NewLine}{Environment.NewLine}… [đã giới hạn phần xem trước {kind} ở {limit:N0} ký tự]";

    private static string ReadLegacyOffice(string path, string extension)
    {
        try
        {
            var type = Type.GetType("DotnetPoi.HWPF.UserModel.HWPFDocument, DotnetPoi.Legacy", false);
            if (extension == ".doc" && type is not null)
            {
                using var stream = File.OpenRead(path);
                dynamic doc = Activator.CreateInstance(type, stream)!;
                return (string)doc.getText();
            }
        }
        catch (Exception ex)
        {
            return $"Không thể đọc tài liệu Office cũ: {ex.GetBaseException().Message}";
        }
        return "Không thể trích xuất văn bản từ định dạng Office cũ này. Hãy mở bằng ứng dụng mặc định.";
    }

    private static string ReadEml(string path)
    {
        var raw = File.ReadAllText(path, Encoding.UTF8);
        var split = raw.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        if (split < 0) split = raw.IndexOf("\n\n", StringComparison.Ordinal);
        return split < 0 ? raw : raw[..split] + Environment.NewLine + Environment.NewLine + raw[(split + (raw.AsSpan(split).StartsWith("\r\n\r\n") ? 4 : 2))..];
    }

    private static Encoding DetectEncoding(string path)
    {
        using var f = File.OpenRead(path);
        Span<byte> b = stackalloc byte[4];
        var n = f.Read(b);
        if (n >= 2 && b[0] == 0xff && b[1] == 0xfe) return Encoding.Unicode;
        if (n >= 2 && b[0] == 0xfe && b[1] == 0xff) return Encoding.BigEndianUnicode;
        if (n >= 3 && b[0] == 0xef && b[1] == 0xbb && b[2] == 0xbf) return Encoding.UTF8;
        return new UTF8Encoding(false, true);
    }

    private static string FormatSize(long n) =>
        n < 1024 ? $"{n} B" : n < 1048576 ? $"{n / 1024d:0.0} KB" : $"{n / 1048576d:0.0} MB";
}
