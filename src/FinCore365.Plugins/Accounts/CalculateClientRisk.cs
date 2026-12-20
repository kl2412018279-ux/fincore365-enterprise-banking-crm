using FinCore365.Plugins.Domain;
using Microsoft.Xrm.Sdk;

namespace FinCore365.Plugins.Accounts
{
    /// <summary>
    /// Sets the risk score and rating whenever a client's risk answers change.
    ///
    /// Registration (both steps synchronous, stage 20 PreOperation, table account):
    ///   Create
    ///   Update - filtering columns: fc_clienttype, fc_countryrisk, fc_complexownership,
    ///            fc_politicallyexposed, fc_riskscore, fc_riskrating
    ///            pre-image "PreImage" with the first four columns
    /// </summary>
    public sealed class CalculateClientRisk : PluginBase
    {
        public const string Country = "fc_countryrisk";
        public const string ComplexOwnership = "fc_complexownership";
        public const string PoliticallyExposed = "fc_politicallyexposed";
        public const string RiskScore = "fc_riskscore";
        public const string Rating = "fc_riskrating";
        public const string PreImageAlias = "PreImage";

        protected override void ExecutePlugin(LocalPluginContext local)
        {
            var target = local.GetTarget(AccountSchema.EntityName);
            if (target == null) return;

            Entity before = null;
            if (local.Context.MessageName == Messages.Update)
            {
                before = local.GetPreImage(PreImageAlias);
                if (before == null)
                {
                    throw new System.InvalidOperationException($"Update step is missing the '{PreImageAlias}' pre-image.");
                }
            }

            if (Current<OptionSetValue>(target, before, AccountSchema.ClientType) == null) return;

            var country = Current<OptionSetValue>(target, before, Country);
            var score = ClientRisk.Score(
                country == null ? (CountryRisk?)null : (CountryRisk)country.Value,
                Current<bool>(target, before, ComplexOwnership),
                Current<bool>(target, before, PoliticallyExposed));
            var rating = ClientRisk.Rate(score);

            // Always overwrite, so nobody can type in a lower score by hand.
            target[RiskScore] = score;
            target[Rating] = new OptionSetValue((int)rating);
            local.Trace($"Risk score {score}, rating {rating}");
        }

        /// <summary>The value the record will have after this save.</summary>
        private static T Current<T>(Entity target, Entity before, string column)
        {
            if (target.Contains(column) || before == null) return target.GetAttributeValue<T>(column);
            return before.GetAttributeValue<T>(column);
        }
    }
}
