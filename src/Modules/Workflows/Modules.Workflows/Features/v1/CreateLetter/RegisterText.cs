using System.Text;
using System.Text.RegularExpressions;

namespace GhaylDocs.Modules.Workflows.Features.v1.CreateLetter;

public static partial class RegisterText
{
    [GeneratedRegex(@"^(?:IN|OUT)-(?:[0-9]{3,}-)?[0-9]{4}-[0-9]{6,}$", RegexOptions.CultureInvariant)]
    internal static partial Regex NumberPattern();

    public static int Year(DateTimeOffset registeredAt) => registeredAt.UtcDateTime.Year;

    public static string Normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var result = new StringBuilder(value.Length);
        foreach (var c in value.Trim().ToUpperInvariant())
        {
            if (c is >= 'ً' and <= 'ٟ' or 'ـ' or 'ٰ') continue;
            result.Append(c switch
            {
                >= '٠' and <= '٩' => (char)('0' + c - '٠'),
                >= '۰' and <= '۹' => (char)('0' + c - '۰'),
                _ => c
            });
        }
        return result.ToString();
    }
}
