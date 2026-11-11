using System.Text;

namespace NetScan.Services;

/// <summary>
/// Writes the user guide to a PDF file using the standard Helvetica font.
/// No extra PDF library is required. The file is a normal multi-page document any reader can open.
/// </summary>
public static class UserGuidePdfWriter
{
    /// <summary>
    /// Creates the user guide PDF at the given path and returns that path.
    /// </summary>
    public static string Write(string outputPath)
    {
        try
        {
            string? folder = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                Directory.CreateDirectory(folder);
            }

            List<string> lines = BuildLines();
            byte[] pdf = BuildPdf(lines);
            File.WriteAllBytes(outputPath, pdf);
            AppLogger.LogInfo($"User guide PDF written. Path={outputPath}, Lines={lines.Count}");
            return outputPath;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to write the user guide PDF.", ex);
            throw;
        }
    }

    /// <summary>
    /// Turns the guide sections into wrapped text lines, with blank lines between paragraphs.
    /// </summary>
    private static List<string> BuildLines()
    {
        var lines = new List<string>
        {
            "TITLE:NetScan User Guide",
            "SUB:Mastermind Corp",
            "BODY:This guide matches the Help tab. It explains how to run a scan, what a usable address is,",
            "BODY:what each checkbox and setting does, and how to open a web page or a session from an open port.",
            "BODY:"
        };

        foreach (UserGuideSection section in UserGuideCatalog.GetSections())
        {
            bool isChild = !string.IsNullOrEmpty(section.ParentId);
            lines.Add((isChild ? "H2:" : "H1:") + section.Title);
            foreach (string paragraph in section.Body.Split(new[] { "\r\n" }, StringSplitOptions.None))
            {
                if (string.IsNullOrWhiteSpace(paragraph))
                {
                    lines.Add("BODY:");
                    continue;
                }

                foreach (string wrapped in Wrap(paragraph, isChild ? 88 : 90))
                {
                    lines.Add("BODY:" + wrapped);
                }
            }

            lines.Add("BODY:");
        }

        return lines;
    }

    /// <summary>
    /// Wraps a paragraph on word boundaries so each PDF line fits the page.
    /// </summary>
    private static IEnumerable<string> Wrap(string paragraph, int width)
    {
        var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var current = new StringBuilder();
        foreach (string word in words)
        {
            if (current.Length == 0)
            {
                current.Append(word);
                continue;
            }

            if (current.Length + 1 + word.Length > width)
            {
                yield return current.ToString();
                current.Clear();
                current.Append(word);
                continue;
            }

            current.Append(' ');
            current.Append(word);
        }

        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }

    /// <summary>
    /// Builds a PDF 1.4 document. Headings use Helvetica-Bold. Body text uses Helvetica.
    /// </summary>
    private static byte[] BuildPdf(List<string> lines)
    {
        const int pageWidth = 612;
        const int pageHeight = 792;
        const int left = 54;
        const int top = 742;
        const int bottom = 54;
        const int bodySize = 10;
        const int leading = 13;

        var pages = new List<string>();
        var commands = new StringBuilder();
        int y = top;

        void StartPage()
        {
            commands.Clear();
            y = top;
        }

        void FinishPage()
        {
            pages.Add(commands.ToString());
        }

        StartPage();
        foreach (string line in lines)
        {
            string kind = line.Length >= 5 ? line[..line.IndexOf(':')] : "BODY";
            string text = line[(kind.Length + 1)..];
            int size = kind switch
            {
                "TITLE" => 18,
                "H1" => 14,
                "H2" => 12,
                "SUB" => 11,
                _ => bodySize
            };
            int gap = kind is "H1" or "TITLE" ? 8 : kind == "H2" ? 6 : 0;
            if (y - leading - gap < bottom)
            {
                FinishPage();
                StartPage();
            }

            y -= gap;
            string font = kind is "TITLE" or "H1" or "H2" or "SUB" ? "F2" : "F1";
            if (!string.IsNullOrEmpty(text))
            {
                commands.Append("BT /").Append(font).Append(' ').Append(size)
                    .Append(" Tf 1 0 0 1 ").Append(left).Append(' ').Append(y)
                    .Append(" Tm (").Append(Escape(text)).Append(") Tj ET\n");
            }

            y -= leading;
        }

        FinishPage();
        return PdfDocumentBuilder.Build(pages, pageWidth, pageHeight);
    }

    private static string Escape(string text) => PdfDocumentBuilder.Escape(text);
}
