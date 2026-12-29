using System;
using FinCore365.Plugins.Domain;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace FinCore365.Plugins.AssetServicing
{
    /// <summary>
    /// Rejects a security with a missing, invalid or duplicate ISIN, and stores the ISIN in upper case.
    ///
    /// Registration (both steps synchronous, stage 10 PreValidation, table fc_security):
    ///   Create
    ///   Update - filtering column: fc_isin
    /// </summary>
    public sealed class ValidateSecurity : PluginBase
    {
        protected override void ExecutePlugin(LocalPluginContext local)
        {
            var target = local.GetTarget(SecuritySchema.EntityName);
            if (target == null) return;

            var isCreate = local.Context.MessageName == Messages.Create;
            if (!isCreate && !target.Contains(SecuritySchema.Isin))
            {
                local.Trace("ISIN not changed; nothing to check.");
                return;
            }

            var isin = Isin.Normalise(target.GetAttributeValue<string>(SecuritySchema.Isin));
            if (!Isin.IsValid(isin))
            {
                throw new InvalidPluginExecutionException(
                    "Enter a valid 12-character ISIN, for example US0378331005. Check it for typing errors.");
            }

            if (IsinIsUsedByAnotherSecurity(local, isin, target.Id))
            {
                throw new InvalidPluginExecutionException("A security with this ISIN already exists.");
            }

            // PreValidation can change the record before it is saved: keep one spelling of every ISIN.
            target[SecuritySchema.Isin] = isin;
        }

        private static bool IsinIsUsedByAnotherSecurity(LocalPluginContext local, string isin, Guid currentId)
        {
            var query = new QueryExpression(SecuritySchema.EntityName)
            {
                ColumnSet = new ColumnSet(false),
                TopCount = 1
            };
            query.Criteria.AddCondition(SecuritySchema.Isin, ConditionOperator.Equal, isin);
            if (currentId != Guid.Empty)
            {
                query.Criteria.AddCondition(SecuritySchema.Id, ConditionOperator.NotEqual, currentId);
            }

            // SYSTEM on purpose, as for LEIs. fc_isin should also be an alternate key, which also lets
            // a data load upsert securities by ISIN instead of creating duplicates.
            return local.CreateSystemService().RetrieveMultiple(query).Entities.Count > 0;
        }
    }
}
