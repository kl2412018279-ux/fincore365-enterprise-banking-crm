namespace FinCore365.Plugins.Domain
{
    /// <summary>
    /// ISIN check (ISO 6166): 2-letter country code, 9 letters or digits, 1 check digit.
    /// Letters become numbers (A=10 ... Z=35), then the Luhn check runs over all the digits.
    /// No Dataverse dependency, so the rule can be tested on its own.
    /// </summary>
    public static class Isin
    {
        public const int Length = 12;

        public static string Normalise(string value) => (value ?? string.Empty).Trim().ToUpperInvariant();

        public static bool IsValid(string value)
        {
            var isin = Normalise(value);
            if (isin.Length != Length) return false;
            if (!IsLetter(isin[0]) || !IsLetter(isin[1])) return false;
            if (!IsDigit(isin[Length - 1])) return false;

            // Expand letters into two digits each, then run Luhn from the right.
            var expanded = new System.Text.StringBuilder(Length * 2);
            foreach (var c in isin)
            {
                if (IsDigit(c)) expanded.Append(c);
                else if (IsLetter(c)) expanded.Append(c - 'A' + 10);
                else return false;
            }

            var sum = 0;
            var doubleIt = false; // the check digit itself is not doubled
            for (var i = expanded.Length - 1; i >= 0; i--)
            {
                var digit = expanded[i] - '0';
                if (doubleIt)
                {
                    digit *= 2;
                    if (digit > 9) digit -= 9;
                }
                sum += digit;
                doubleIt = !doubleIt;
            }
            return sum % 10 == 0;
        }

        private static bool IsLetter(char c) => c >= 'A' && c <= 'Z';
        private static bool IsDigit(char c) => c >= '0' && c <= '9';
    }
}
