using System.Net;
using System.Text.RegularExpressions;

namespace LutzPath.JobApplicationService.Discovery;

public static class PostingText
{
    // Preserve paragraph breaks and list items. The UI renders the result as text.
    public static string FromHtml(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return "";
        var text = WebUtility.HtmlDecode(content);
        text = Regex.Replace(text, @"<li\b[^>]*>", "\n• ", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<(br\b[^>]*|/p|/div|/h[1-6]|/ul|/ol)>", "\n\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"</?[a-zA-Z][^>]*>", "");
        text = WebUtility.HtmlDecode(text).Replace('\u00a0', ' ').Replace("\r", "");
        return Regex.Replace(text, @"\n{3,}", "\n\n").Trim();
    }
}
