using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace AutoElite.Web.Theory;

/// <summary>
/// Shows the text of an article written in the small part of Markdown the editor offers: headings «## », list items
/// «- », bold «**» and italics «*». The text is encoded first, so nothing but these tags reaches the page.
/// </summary>
public static partial class ArticleText
{
    /// <summary>Turns the text of an article into markup.</summary>
    /// <param name="body">The text.</param>
    /// <returns>The markup, safe to show.</returns>
    public static MarkupString Render(string? body)
    {
        var html = new StringBuilder();
        var paragraph = new List<string>();
        var inList = false;

        void CloseParagraph()
        {
            if (paragraph.Count == 0)
                return;

            html.Append("<p>").Append(string.Join("<br>", paragraph)).Append("</p>");
            paragraph.Clear();
        }

        void CloseList()
        {
            if (!inList)
                return;

            html.Append("</ul>");
            inList = false;
        }

        foreach (var raw in (body ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.Length == 0)
            {
                CloseParagraph();
                CloseList();
            }
            else if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                CloseParagraph();
                CloseList();
                html.Append("<h3>").Append(Inline(line[3..])).Append("</h3>");
            }
            else if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                CloseParagraph();
                if (!inList)
                {
                    html.Append("<ul>");
                    inList = true;
                }

                html.Append("<li>").Append(Inline(line[2..])).Append("</li>");
            }
            else
            {
                CloseList();
                paragraph.Add(Inline(line));
            }
        }

        CloseParagraph();
        CloseList();

        return new MarkupString(html.ToString());
    }

    private static string Inline(string text)
    {
        var encoded = WebUtility.HtmlEncode(text);
        encoded = Bold().Replace(encoded, "<strong>$1</strong>");

        return Italic().Replace(encoded, "<em>$1</em>");
    }

    [GeneratedRegex(@"\*\*(.+?)\*\*")]
    private static partial Regex Bold();

    [GeneratedRegex(@"\*(.+?)\*")]
    private static partial Regex Italic();
}
