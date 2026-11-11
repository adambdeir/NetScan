using System.Text;

namespace NetScan.Services;

/// <summary>
/// Assembles a PDF 1.4 file from already-written page content streams.
/// Every page can use /F1 (Helvetica) and /F2 (Helvetica-Bold), so no font files need to be embedded.
/// Used by the user guide and the scan results report so both produce the same standard PDF structure.
/// </summary>
public static class PdfDocumentBuilder
{
    /// <summary>
    /// Builds the complete PDF: catalog, page tree, the two fonts, then one page and one content
    /// stream per entry in pageStreams, followed by the cross-reference table and trailer.
    /// </summary>
    public static byte[] Build(IReadOnlyList<string> pageStreams, int pageWidth, int pageHeight)
    {
        var objects = new List<byte[]>();
        void AddObject(string content)
        {
            objects.Add(Encoding.ASCII.GetBytes(content));
        }

        // Object numbers: 1 catalog, 2 pages, 3 font, 4 bold font, then pairs of page and content.
        int pageCount = Math.Max(pageStreams.Count, 1);
        const int firstPageObject = 5;
        var kids = new StringBuilder();
        for (int index = 0; index < pageCount; index++)
        {
            if (index > 0)
            {
                kids.Append(' ');
            }

            kids.Append(firstPageObject + (index * 2)).Append(" 0 R");
        }

        AddObject("<< /Type /Catalog /Pages 2 0 R >>");
        AddObject($"<< /Type /Pages /Kids [{kids}] /Count {pageCount} >>");
        AddObject("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        AddObject("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

        for (int index = 0; index < pageCount; index++)
        {
            int pageObject = firstPageObject + (index * 2);
            int contentObject = pageObject + 1;
            string content = index < pageStreams.Count ? pageStreams[index] : string.Empty;
            byte[] stream = Encoding.ASCII.GetBytes(content);
            AddObject($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {pageWidth} {pageHeight}] /Contents {contentObject} 0 R /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> >>");
            AddObject($"<< /Length {stream.Length} >>\nstream\n{content}endstream");
        }

        using var output = new MemoryStream();
        void WriteAscii(string value)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(value);
            output.Write(bytes, 0, bytes.Length);
        }

        WriteAscii("%PDF-1.4\n");
        var offsets = new int[objects.Count + 1];
        for (int index = 0; index < objects.Count; index++)
        {
            offsets[index + 1] = (int)output.Length;
            WriteAscii($"{index + 1} 0 obj\n");
            output.Write(objects[index], 0, objects[index].Length);
            WriteAscii("\nendobj\n");
        }

        int xref = (int)output.Length;
        WriteAscii($"xref\n0 {objects.Count + 1}\n");
        WriteAscii("0000000000 65535 f \n");
        for (int index = 1; index <= objects.Count; index++)
        {
            WriteAscii(offsets[index].ToString("D10") + " 00000 n \n");
        }

        WriteAscii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");
        return output.ToArray();
    }

    /// <summary>
    /// Makes text safe inside a PDF string: escapes the three special characters and replaces
    /// anything outside printable ASCII, because the content stream is written as ASCII.
    /// </summary>
    public static string Escape(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (char character in text)
        {
            switch (character)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '(':
                    builder.Append("\\(");
                    break;
                case ')':
                    builder.Append("\\)");
                    break;
                case '\u2014':
                case '\u2013':
                    builder.Append('-');
                    break;
                case '\u2022':
                case '\u00B7':
                    builder.Append('*');
                    break;
                default:
                    builder.Append(character is >= ' ' and <= '~' ? character : '?');
                    break;
            }
        }

        return builder.ToString();
    }
}
