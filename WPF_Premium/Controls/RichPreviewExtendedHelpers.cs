using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml.Linq;

namespace WPF_Premium.Controls;

internal static class RichPreviewExtendedHelpers
{
    public static UIElement CreateEbookPreview(string path, string extension, Action showSource)
    {
        var flowDoc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI, Georgia, Arial"),
            FontSize = 14,
            PagePadding = new Thickness(28),
            ColumnWidth = double.PositiveInfinity
        };
        flowDoc.SetResourceReference(FlowDocument.BackgroundProperty, "BackgroundBrush");
        flowDoc.SetResourceReference(FlowDocument.ForegroundProperty, "ForegroundBrush");

        string headerLabel;
        if (extension == ".epub")
        {
            headerLabel = "Sách điện tử EPUB";
            PopulateEpubDocument(path, flowDoc);
        }
        else
        {
            headerLabel = "Sách điện tử FictionBook (.fb2)";
            PopulateFb2Document(path, flowDoc);
        }

        return BuildFlowPreviewShell(headerLabel, flowDoc, showSource);
    }

    public static UIElement CreateFontPreview(string path, Action showSource)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var bar = CreateToolbarBar($"Phông chữ ({Path.GetExtension(path).TrimStart('.').ToUpperInvariant()})", showSource);
        Grid.SetRow(bar, 0);
        root.Children.Add(bar);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(24)
        };
        var stack = new StackPanel();

        var uri = new Uri(Path.GetFullPath(path));
        var glyph = new GlyphTypeface(uri);
        var families = Fonts.GetFontFamilies(uri);
        var family = families.FirstOrDefault() ?? new FontFamily(uri, $"./#{glyph.FamilyNames.Values.FirstOrDefault() ?? Path.GetFileNameWithoutExtension(path)}");

        var familyName = glyph.FamilyNames.TryGetValue(System.Globalization.CultureInfo.CurrentUICulture, out var locName)
            ? locName
            : glyph.FamilyNames.Values.FirstOrDefault() ?? Path.GetFileNameWithoutExtension(path);
        var version = glyph.VersionStrings.Values.FirstOrDefault() ?? "-";
        var copyright = glyph.Copyrights.Values.FirstOrDefault() ?? "-";

        stack.Children.Add(new TextBlock
        {
            Text = familyName,
            FontSize = 24,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 6)
        });
        stack.Children.Add(new TextBlock
        {
            Text = $"Kiểu: {glyph.Weight} · {glyph.Style} · Số glyph: {glyph.GlyphCount:N0} · Phiên bản: {version}",
            Foreground = Application.Current?.TryFindResource("MutedForegroundBrush") as Brush ?? Brushes.Gray,
            Margin = new Thickness(0, 0, 0, 4),
            TextWrapping = TextWrapping.Wrap
        });
        if (!string.IsNullOrWhiteSpace(copyright) && copyright != "-")
        {
            stack.Children.Add(new TextBlock
            {
                Text = copyright,
                FontSize = 11.5,
                Foreground = Application.Current?.TryFindResource("MutedForegroundBrush") as Brush ?? Brushes.Gray,
                Margin = new Thickness(0, 0, 0, 14),
                TextWrapping = TextWrapping.Wrap
            });
        }

        stack.Children.Add(new Separator { Margin = new Thickness(0, 4, 0, 16) });

        const string samplePrimary = "The quick brown fox jumps over the lazy dog.";
        const string sampleVietnamese = "Tiếng Việt: Ă Â Đ Ê Ô Ơ Ư · ă â đ ê ô ơ ư · 0123456789 !@#$%&*";

        foreach (var size in new[] { 12d, 16d, 22d, 30d, 42d })
        {
            stack.Children.Add(new TextBlock
            {
                Text = $"{size:0} pt",
                FontSize = 11,
                Foreground = Application.Current?.TryFindResource("MutedForegroundBrush") as Brush ?? Brushes.Gray,
                Margin = new Thickness(0, 6, 0, 2)
            });
            stack.Children.Add(new TextBlock
            {
                Text = samplePrimary,
                FontFamily = family,
                FontSize = size,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 2)
            });
            stack.Children.Add(new TextBlock
            {
                Text = sampleVietnamese,
                FontFamily = family,
                FontSize = size * 0.85,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });
        }

        scroll.Content = stack;
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);
        return root;
    }

    public static UIElement CreateCertificatePreview(string path, Action showSource)
    {
        X509Certificate2 cert;
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".pem")
        {
            var pemText = File.ReadAllText(path);
            cert = X509Certificate2.CreateFromPem(pemText);
        }
        else
        {
            cert = X509CertificateLoader.LoadCertificateFromFile(path);
        }

        using (cert)
        {
            var flowDoc = new FlowDocument
            {
                FontFamily = new FontFamily("Segoe UI, Arial"),
                FontSize = 13.5,
                PagePadding = new Thickness(24),
                ColumnWidth = double.PositiveInfinity
            };
            flowDoc.SetResourceReference(FlowDocument.BackgroundProperty, "BackgroundBrush");
            flowDoc.SetResourceReference(FlowDocument.ForegroundProperty, "ForegroundBrush");

            var isValidNow = DateTime.Now >= cert.NotBefore && DateTime.Now <= cert.NotAfter;
            flowDoc.Blocks.Add(new Paragraph(new Run(cert.GetNameInfo(X509NameType.SimpleName, false) ?? cert.Subject))
            {
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var lines = new (string Label, string Value)[]
            {
                ("Trạng thái thời hạn", isValidNow ? "Còn hiệu lực" : "Hết hạn / Chưa có hiệu lực"),
                ("Chủ thể (Subject)", cert.Subject),
                ("Tổ chức cấp (Issuer)", cert.Issuer),
                ("Hiệu lực từ", cert.NotBefore.ToString("yyyy-MM-dd HH:mm:ss")),
                ("Hết hạn vào", cert.NotAfter.ToString("yyyy-MM-dd HH:mm:ss")),
                ("Số sê-ri (Serial)", cert.SerialNumber),
                ("Thumbprint (SHA-1)", cert.Thumbprint),
                ("Thuật toán chữ ký", cert.SignatureAlgorithm.FriendlyName ?? cert.SignatureAlgorithm.Value ?? "-"),
                ("Phiên bản", $"v{cert.Version}")
            };

            foreach (var (label, value) in lines)
            {
                var p = new Paragraph { Margin = new Thickness(0, 0, 0, 5) };
                p.Inlines.Add(new Run($"{label}: ") { FontWeight = FontWeights.SemiBold });
                p.Inlines.Add(new Run(value));
                flowDoc.Blocks.Add(p);
            }

            return BuildFlowPreviewShell("Chứng chỉ số X.509", flowDoc, showSource);
        }
    }

    private static UIElement BuildFlowPreviewShell(string label, FlowDocument flowDoc, Action showSource)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var barBorder = CreateToolbarBar(label, showSource);
        var viewer = new FlowDocumentScrollViewer
        {
            Document = flowDoc,
            IsToolBarVisible = false,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        viewer.SetResourceReference(Control.BackgroundProperty, "BackgroundBrush");
        viewer.SetResourceReference(Control.ForegroundProperty, "ForegroundBrush");

        Grid.SetRow(barBorder, 0);
        Grid.SetRow(viewer, 1);
        root.Children.Add(barBorder);
        root.Children.Add(viewer);
        return root;
    }

    private static Border CreateToolbarBar(string labelText, Action showSource)
    {
        var bar = new DockPanel { Margin = new Thickness(8, 5, 8, 5), LastChildFill = false };
        var label = new TextBlock
        {
            Text = labelText,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = Application.Current?.TryFindResource("MutedForegroundBrush") as Brush ?? Brushes.Gray
        };
        var sourceBtn = new Button { Content = "Xem văn bản / mã nguồn", Height = 27, Padding = new Thickness(10, 2, 10, 2) };
        if (Application.Current?.TryFindResource("ButtonOutline") is Style btnStyle) sourceBtn.Style = btnStyle;
        sourceBtn.Click += (_, _) => showSource();
        DockPanel.SetDock(sourceBtn, Dock.Right);
        bar.Children.Add(sourceBtn);
        bar.Children.Add(label);

        return new Border
        {
            BorderThickness = new Thickness(0, 0, 0, 1),
            BorderBrush = Application.Current?.TryFindResource("BorderBrush") as Brush ?? Brushes.LightGray,
            Child = bar
        };
    }

    private static void PopulateEpubDocument(string path, FlowDocument flowDoc)
    {
        using var archive = ZipFile.OpenRead(path);
        var containerEntry = archive.GetEntry("META-INF/container.xml");
        string? opfPath = null;
        if (containerEntry is not null)
        {
            using var cs = containerEntry.Open();
            var containerDoc = XDocument.Load(cs);
            opfPath = containerDoc.Descendants()
                .FirstOrDefault(e => e.Name.LocalName == "rootfile")?
                .Attribute("full-path")?.Value;
        }

        opfPath ??= archive.Entries.FirstOrDefault(e => e.FullName.EndsWith(".opf", StringComparison.OrdinalIgnoreCase))?.FullName;
        var chapterPaths = new List<string>();

        if (!string.IsNullOrEmpty(opfPath))
        {
            var opfEntry = archive.GetEntry(opfPath);
            if (opfEntry is not null)
            {
                using var os = opfEntry.Open();
                var opfDoc = XDocument.Load(os);
                var opfDir = Path.GetDirectoryName(opfPath)?.Replace('\\', '/') ?? string.Empty;

                var title = opfDoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "title")?.Value?.Trim();
                var creator = opfDoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "creator")?.Value?.Trim();
                var description = opfDoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "description")?.Value?.Trim();

                if (!string.IsNullOrEmpty(title))
                {
                    flowDoc.Blocks.Add(new Paragraph(new Run(title)) { FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
                }
                if (!string.IsNullOrEmpty(creator))
                {
                    var authorPara = new Paragraph(new Run($"Tác giả: {creator}")) { FontSize = 13, Margin = new Thickness(0, 0, 0, 8) };
                    authorPara.SetResourceReference(TextElement.ForegroundProperty, "MutedForegroundBrush");
                    flowDoc.Blocks.Add(authorPara);
                }
                if (!string.IsNullOrEmpty(description))
                {
                    flowDoc.Blocks.Add(new Paragraph(new Run(StripHtmlTags(description))) { FontStyle = FontStyles.Italic, Margin = new Thickness(0, 0, 0, 14) });
                }

                var manifest = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var item in opfDoc.Descendants().Where(e => e.Name.LocalName == "item"))
                {
                    var id = item.Attribute("id")?.Value;
                    var href = item.Attribute("href")?.Value;
                    var mediaType = item.Attribute("media-type")?.Value ?? string.Empty;
                    if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(href) &&
                        (mediaType.Contains("html", StringComparison.OrdinalIgnoreCase) ||
                         href.EndsWith(".xhtml", StringComparison.OrdinalIgnoreCase) ||
                         href.EndsWith(".html", StringComparison.OrdinalIgnoreCase) ||
                         href.EndsWith(".htm", StringComparison.OrdinalIgnoreCase)))
                    {
                        var combined = string.IsNullOrEmpty(opfDir) ? Uri.UnescapeDataString(href) : $"{opfDir}/{Uri.UnescapeDataString(href)}";
                        manifest[id] = combined.TrimStart('/');
                    }
                }

                foreach (var itemRef in opfDoc.Descendants().Where(e => e.Name.LocalName == "itemref"))
                {
                    var idRef = itemRef.Attribute("idref")?.Value;
                    if (!string.IsNullOrEmpty(idRef) && manifest.TryGetValue(idRef, out var target))
                    {
                        chapterPaths.Add(target);
                    }
                }
            }
        }

        if (chapterPaths.Count == 0)
        {
            chapterPaths.AddRange(archive.Entries
                .Where(e => e.FullName.EndsWith(".xhtml", StringComparison.OrdinalIgnoreCase) ||
                            e.FullName.EndsWith(".html", StringComparison.OrdinalIgnoreCase) ||
                            e.FullName.EndsWith(".htm", StringComparison.OrdinalIgnoreCase))
                .Select(e => e.FullName)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase));
        }

        var totalChars = 0;
        const int maxChars = 200_000;
        foreach (var chapterPath in chapterPaths.Take(80))
        {
            var entry = archive.GetEntry(chapterPath);
            if (entry is null) continue;
            using var stream = entry.Open();
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var html = reader.ReadToEnd();
            var plain = StripHtmlTags(html);
            if (string.IsNullOrWhiteSpace(plain)) continue;

            foreach (var line in plain.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                flowDoc.Blocks.Add(new Paragraph(new Run(line)) { Margin = new Thickness(0, 0, 0, 8), LineHeight = 22 });
                totalChars += line.Length;
                if (totalChars >= maxChars) break;
            }
            if (totalChars >= maxChars) break;
        }

        if (flowDoc.Blocks.Count == 0)
        {
            flowDoc.Blocks.Add(new Paragraph(new Run("(Tệp EPUB không có nội dung văn bản đọc được)")) { FontStyle = FontStyles.Italic });
        }
    }

    private static void PopulateFb2Document(string path, FlowDocument flowDoc)
    {
        var doc = XDocument.Load(path);
        var title = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "book-title")?.Value?.Trim();
        if (!string.IsNullOrEmpty(title))
        {
            flowDoc.Blocks.Add(new Paragraph(new Run(title)) { FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
        }

        var authorEl = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "author");
        if (authorEl is not null)
        {
            var parts = new[] { "first-name", "middle-name", "last-name" }
                .Select(n => authorEl.Elements().FirstOrDefault(e => e.Name.LocalName == n)?.Value?.Trim())
                .Where(s => !string.IsNullOrEmpty(s));
            var author = string.Join(" ", parts);
            if (!string.IsNullOrEmpty(author))
            {
                var p = new Paragraph(new Run($"Tác giả: {author}")) { FontSize = 13, Margin = new Thickness(0, 0, 0, 12) };
                p.SetResourceReference(TextElement.ForegroundProperty, "MutedForegroundBrush");
                flowDoc.Blocks.Add(p);
            }
        }

        var totalChars = 0;
        const int maxChars = 200_000;
        foreach (var body in doc.Descendants().Where(e => e.Name.LocalName == "body"))
        {
            foreach (var el in body.Descendants())
            {
                if (el.Name.LocalName == "title")
                {
                    var text = string.Join(" ", el.Descendants().Where(x => x.Name.LocalName == "p").Select(x => x.Value.Trim())).Trim();
                    if (!string.IsNullOrEmpty(text))
                    {
                        flowDoc.Blocks.Add(new Paragraph(new Run(text)) { FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 6) });
                        totalChars += text.Length;
                    }
                }
                else if (el.Name.LocalName == "p" && el.Parent?.Name.LocalName != "title")
                {
                    var text = el.Value.Trim();
                    if (!string.IsNullOrEmpty(text))
                    {
                        flowDoc.Blocks.Add(new Paragraph(new Run(text)) { Margin = new Thickness(0, 0, 0, 8), LineHeight = 22 });
                        totalChars += text.Length;
                    }
                }
                if (totalChars >= maxChars) break;
            }
            if (totalChars >= maxChars) break;
        }
    }

    private static string StripHtmlTags(string html)
    {
        var cleaned = Regex.Replace(html, @"<(script|style|head)\b[^>]*>[\s\S]*?</\1>", string.Empty, RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"</(p|div|li|tr|h[1-6]|section|article|blockquote)>", "\n", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"<[^>]+>", string.Empty);
        return WebUtility.HtmlDecode(cleaned).Replace("\r\n", "\n");
    }
}
