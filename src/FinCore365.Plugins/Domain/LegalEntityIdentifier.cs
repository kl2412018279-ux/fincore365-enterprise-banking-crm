namespace FinCore365.Plugins.Domain
{
    /// <summary>
    /// LEI check (ISO 17442): 18 letters or digits, then 2 check digits (ISO 7064 MOD 97-10).
    /// No Dataverse dependency, so the rule can be tested on its own.
    /// </summary>
    public static class LegalEntityIdentifier
    {
        public const int Length = 20;

        public static string Normalise(string value) => (value ?? string.Empty).Trim().ToUpperInvariant();

        public static bool IsValid(string value)
        {
            var lei = Normalise(value);
            if (lei.Length != Length) return false;

            var remainder = 0;
            for (var i = 0; i < lei.Length; i++)
            {
                var c = lei[i];
                if (c >= '0' && c <= '9')
                {
                    remainder = (remainder * 10 + (c - '0')) % 97;
                }
                else if (c >= 'A' && c <= 'Z' && i < Length - 2)
                {
                    // A=10 ... Z=35, so a letter contributes two decimal digits
                    remainder = (remainder * 100 + (c - 'A' + 10)) % 97;
                }
                else
                {
                    return false;
                }
            }
            return remainder == 1;
        }
    }
}
