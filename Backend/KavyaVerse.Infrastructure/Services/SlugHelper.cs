using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace KavyaVerse.Infrastructure.Services;

public static partial class SlugHelper
{
    [GeneratedRegex(@"[^a-z0-9\s-]")]
    private static partial Regex NonSlugCharsRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"-+")]
    private static partial Regex MultipleHyphensRegex();

    public static string GenerateBaseSlug(string input, string fallbackPrefix = "kavya")
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return fallbackPrefix;
        }

        var normalized = input.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }

        var ascii = builder.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        ascii = NonSlugCharsRegex().Replace(ascii, " ");
        ascii = WhitespaceRegex().Replace(ascii.Trim(), "-");
        ascii = MultipleHyphensRegex().Replace(ascii, "-").Trim('-');

        if (string.IsNullOrWhiteSpace(ascii))
        {
            return fallbackPrefix;
        }

        return ascii.Length > 180 ? ascii[..180].TrimEnd('-') : ascii;
    }
}
