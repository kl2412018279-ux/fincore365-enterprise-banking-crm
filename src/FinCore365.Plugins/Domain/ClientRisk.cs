namespace FinCore365.Plugins.Domain
{
    /// <summary>Values match the fc_countryrisk choice column in Dataverse.</summary>
    public enum CountryRisk { Low = 100000000, Medium = 100000001, High = 100000002 }

    /// <summary>Values match the fc_riskrating choice column in Dataverse.</summary>
    public enum RiskRating { Low = 100000000, Medium = 100000001, High = 100000002 }

    /// <summary>Demonstration scoring only. Not a certified compliance model.</summary>
    public static class ClientRisk
    {
        public static int Score(CountryRisk? country, bool complexOwnership, bool politicallyExposed)
        {
            var score = CountryPoints(country);
            if (complexOwnership) score += 30;
            // STEP 4: add 30 points when politicallyExposed is true
            return score;
        }

        public static RiskRating Rate(int score)
        {
            if (score >= 60) return RiskRating.High;
            if (score >= 30) return RiskRating.Medium;
            return RiskRating.Low;
        }

        private static int CountryPoints(CountryRisk? country)
        {
            switch (country)
            {
                case CountryRisk.Low: return 0;
                case CountryRisk.Medium: return 20;
                default: return 40; // High, or not assessed yet: assume the worst
            }
        }
    }
}
