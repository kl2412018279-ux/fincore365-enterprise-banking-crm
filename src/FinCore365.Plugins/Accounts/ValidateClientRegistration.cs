using System;
using FinCore365.Plugins.Domain;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace FinCore365.Plugins.Accounts
{
    /// <summary>
    /// Rejects an institutional client with no name, an invalid LEI or an LEI already in use.
    ///
    /// Registration (both steps synchronous, stage 10 PreValidation, table account):
    ///   Create
    ///   Update - filtering columns: name, fc_clienttype, fc_lei
    ///            pre-image "PreImage" with the same three columns
    /// </summary>
    public sealed class ValidateClientRegistration : PluginBase
    {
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
                    // Fail loudly: skipping here would silently switch the rules off.
                    throw new InvalidOperationException($"Update step is missing the '{PreImageAlias}' pre-image.");
                }
            }

            if (Current<OptionSetValue>(target, before, AccountSchema.ClientType) == null)
            {
                local.Trace("No client type set; institutional client rules skipped.");
                return;
            }

            if (string.IsNullOrWhiteSpace(Current<string>(target, before, AccountSchema.Name)))
            {
                throw new InvalidPluginExecutionException("Enter the client's legal name.");
            }

            var lei = LegalEntityIdentifier.Normalise(Current<string>(target, before, AccountSchema.Lei));
            if (!LegalEntityIdentifier.IsValid(lei))
            {
                throw new InvalidPluginExecutionException(
                    "Enter a valid 20-character Legal Entity Identifier (LEI). Check it for typing errors.");
            }

            if (LeiIsUsedByAnotherClient(local, lei, target.Id))
            {
                // Don't name the other client: this user may not be allowed to see it.
                throw new InvalidPluginExecutionException(
                    "A client with this LEI is already registered. Contact the Compliance team.");
            }
        }

        /// <summary>The value the record will have after the save, including a column being cleared.</summary>
        private static T Current<T>(Entity target, Entity before, string column) where T : class
        {
            if (target.Contains(column)) return target.GetAttributeValue<T>(column);
            return before?.GetAttributeValue<T>(column);
        }

        private static bool LeiIsUsedByAnotherClient(LocalPluginContext local, string lei, Guid currentId)
        {
            var query = new QueryExpression(AccountSchema.EntityName)
            {
                ColumnSet = new ColumnSet(false),
                TopCount = 1
            };
            query.Criteria.AddCondition(AccountSchema.Lei, ConditionOperator.Equal, lei);
            if (currentId != Guid.Empty)
            {
                query.Criteria.AddCondition(AccountSchema.Id, ConditionOperator.NotEqual, currentId);
            }

            // SYSTEM on purpose: a duplicate the caller cannot see is still a duplicate.
            // Two simultaneous saves can both pass this check, so fc_lei also needs an alternate key.
            return local.CreateSystemService().RetrieveMultiple(query).Entities.Count > 0;
        }
    }
}
