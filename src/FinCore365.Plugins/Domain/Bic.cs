using System.Text.RegularExpressions;

namespace FinCore365.Plugins.Domain
{
    /// <summary>
    /// SWIFT BIC format (ISO 9362): 4-letter bank code, 2-letter country, 2-character location,
    /// and an optional 3-character branch. This checks the format only, not that the bank exists.
    /// </summary>
    public static class Bic
    {
        private static readonly Regex Pattern =
            new Regex("^[A-Z]{4}[A-Z]{2}[A-Z0-9]{2}([A-Z0-9]{3})?$", RegexOptions.CultureInvariant);

        public static string Normalise(string value) => (value ?? string.Empty).Trim().ToUpperInvariant();

        public static bool IsValid(string value) => Pattern.IsMatch(Normalise(value));
    }
}
