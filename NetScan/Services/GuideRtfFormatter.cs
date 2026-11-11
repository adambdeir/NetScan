using System.Text;
using System.Text.RegularExpressions;

namespace NetScan.Services;

/// <summary>
/// Turns a plain guide section into RTF for the Help reading pane.
/// Paragraphs get line and paragraph spacing. Numbered steps get a hanging indent with an accent number.
/// A short lead-in such as "What you should see:" or "How it works:" is set in a bold heading color.
/// </summary>
public static class GuideRtfFormatter
{
    private static readonly Regex StepPattern = new(@"^(\d+)\.\s+(.*)$", RegexOptions.Compiled);

    private static readonly Regex LeadInPattern = new(
        @"^((?:What|How|Why|Ports|Checked|Unchecked|Example)[^:.]{0,70}):\s+(.*)$",
        RegexOptions.Compiled);

    /// <summary>
    /// Builds the RTF document for one section body.
    /// </summary>
    public static string Build(string body)
    {
        var rtf = new StringBuilder();
        rtf.Append(@"{\rtf1\ansi\ansicpg1252\deff0");
        rtf.Append(@"{\fonttbl{\f0\fnil Segoe UI;}{\f1\fnil Segoe UI Semibold;}}");
        // Color 1 body, 2 heading, 3 accent.
        rtf.Append(@"{\colortbl ;\red51\green65\blue85;\red15\green23\blue42;\red37\green99\blue235;}");
        rtf.Append(@"\viewkind4\uc1");

        string[] paragraphs = (body ?? string.Empty).Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        foreach (string raw in paragraphs)
        {
            string paragraph = raw.Trim();
            if (paragraph.Length == 0)
            {
                continue;
            }

            Match step = StepPattern.Match(paragraph);
            if (step.Success)
            {
                rtf.Append(@"\pard\tx420\fi-420\li420\sa140\sl330\slmult1\f1\fs22\cf3 ");
                rtf.Append(Escape(step.Groups[1].Value)).Append('.');
                rtf.Append(@"\tab\f0\cf1 ");
                AppendWithLeadIn(rtf, step.Groups[2].Value);
                rtf.Append(@"\par");
                continue;
            }

            rtf.Append(@"\pard\sa220\sl340\slmult1\f0\fs22\cf1 ");
            AppendWithLeadIn(rtf, paragraph);
            rtf.Append(@"\par");
        }

        rtf.Append('}');
        return rtf.ToString();
    }

    /// <summary>
    /// Writes the paragraph, setting a recognized lead-in in the heading font and color.
    /// </summary>
    private static void AppendWithLeadIn(StringBuilder rtf, string text)
    {
        Match leadIn = LeadInPattern.Match(text);
        if (!leadIn.Success)
        {
            rtf.Append(Escape(text));
            return;
        }

        rtf.Append(@"{\f1\cf2 ").Append(Escape(leadIn.Groups[1].Value)).Append(@":}\f0\cf1  ");
        rtf.Append(Escape(leadIn.Groups[2].Value));
    }

    /// <summary>
    /// Escapes RTF control characters and writes anything outside ASCII as a Unicode escape.
    /// </summary>
    private static string Escape(string text)
    {
        var builder = new StringBuilder(text.Length + 16);
        foreach (char character in text)
        {
            switch (character)
            {
                case '\\':
                    builder.Append(@"\\");
                    break;
                case '{':
                    builder.Append(@"\{");
                    break;
                case '}':
                    builder.Append(@"\}");
                    break;
                default:
                    if (character > 127)
                    {
                        builder.Append(@"\u").Append((short)character).Append('?');
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        return builder.ToString();
    }
}
