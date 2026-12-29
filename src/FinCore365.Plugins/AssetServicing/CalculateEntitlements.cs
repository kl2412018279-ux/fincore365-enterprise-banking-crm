using System;
using FinCore365.Plugins.Domain;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace FinCore365.Plugins.AssetServicing
{
    /// <summary>
    /// Custom API fc_CalculateEntitlements, bound to fc_corporateaction.
    /// Creates one entitlement per client holding of the security (units x rate, less withholding tax),
    /// then marks the corporate action as calculated.
    ///
    /// Custom API definition:
    ///   Unique name fc_CalculateEntitlements, binding type Entity (fc_corporateaction), not a function.
    ///   Response properties: EntitlementCount (Integer), TotalNetAmount (Decimal).
    ///   Plugin type: this class. It runs in the main operation, inside the database transaction,
    ///   so if one entitlement fails nothing is saved.
    ///   Needs the column fc_calculationrequestedon (Date and Time) on fc_corporateaction for the row lock.
    ///
    /// Simplification: it uses the holdings at the time of the call. A real custodian would use a
    /// snapshot of positions at the record date.
    /// </summary>
    public sealed class CalculateEntitlements : PluginBase
    {
        private const int PageSize = 500;

        protected override void ExecutePlugin(LocalPluginContext local)
        {
            if (!(local.Context.InputParameters.Contains("Target")
                  && local.Context.InputParameters["Target"] is EntityReference actionRef
                  && actionRef.LogicalName == CorporateActionSchema.EntityName))
            {
                throw new InvalidPluginExecutionException("Run this action on a corporate action record.");
            }

            var service = local.CreateSystemService();

            // Double-click protection: writing to the record first takes a row lock that lasts until
            // this transaction ends. A second call waits here, and when it continues it reads the
            // status below as "Entitlements Calculated" and stops. If this call fails, the whole
            // transaction rolls back, including this write.
            var lockWrite = new Entity(CorporateActionSchema.EntityName, actionRef.Id);
            lockWrite[CorporateActionSchema.CalculationRequestedOn] = DateTime.UtcNow;
            service.Update(lockWrite);

            var action = service.Retrieve(CorporateActionSchema.EntityName, actionRef.Id, new ColumnSet(
                CorporateActionSchema.Security,
                CorporateActionSchema.RecordDate,
                CorporateActionSchema.RatePerUnit,
                CorporateActionSchema.WithholdingTaxPercent,
                CorporateActionSchema.Status));

            // Running twice must not pay clients twice.
            var status = action.GetAttributeValue<OptionSetValue>(CorporateActionSchema.Status)?.Value;
            if (status != CorporateActionSchema.StatusAnnounced)
            {
                throw new InvalidPluginExecutionException(
                    "Entitlements can only be calculated once, for an announced corporate action.");
            }

            var security = action.GetAttributeValue<EntityReference>(CorporateActionSchema.Security);
            var recordDate = action.GetAttributeValue<DateTime?>(CorporateActionSchema.RecordDate);
            var rate = action.GetAttributeValue<decimal?>(CorporateActionSchema.RatePerUnit);
            var taxPercent = action.GetAttributeValue<decimal?>(CorporateActionSchema.WithholdingTaxPercent) ?? 0m;

            if (security == null || recordDate == null || rate == null || rate <= 0)
            {
                throw new InvalidPluginExecutionException(
                    "Fill in the security, record date and a rate per unit above zero first.");
            }
            if (recordDate.Value.Date > DateTime.UtcNow.Date)
            {
                throw new InvalidPluginExecutionException(
                    "Holdings are only final on the record date. Calculate entitlements after it.");
            }

            var count = 0;
            var totalNet = 0m;
            foreach (var holding in HoldingsOf(service, security.Id))
            {
                var units = holding.GetAttributeValue<decimal?>(HoldingSchema.Units) ?? 0m;
                if (units <= 0) continue;

                var amounts = EntitlementCalculator.Calculate(units, rate.Value, taxPercent);
                var entitlement = new Entity(EntitlementSchema.EntityName);
                entitlement[EntitlementSchema.CorporateAction] = actionRef;
                entitlement[EntitlementSchema.Holding] = holding.ToEntityReference();
                entitlement[EntitlementSchema.Client] = holding.GetAttributeValue<EntityReference>(HoldingSchema.Client);
                entitlement[EntitlementSchema.Units] = units;
                entitlement[EntitlementSchema.GrossAmount] = amounts.Gross;
                entitlement[EntitlementSchema.TaxAmount] = amounts.Tax;
                entitlement[EntitlementSchema.NetAmount] = amounts.Net;
                service.Create(entitlement);

                count++;
                totalNet += amounts.Net;
            }

            var update = new Entity(CorporateActionSchema.EntityName, actionRef.Id);
            update[CorporateActionSchema.Status] = new OptionSetValue(CorporateActionSchema.StatusEntitlementsCalculated);
            service.Update(update);

            local.Trace($"Created {count} entitlements, total net {totalNet}");
            local.Context.OutputParameters[CalculateEntitlementsApi.OutputCount] = count;
            local.Context.OutputParameters[CalculateEntitlementsApi.OutputTotalNet] = totalNet;
        }

        /// <summary>Reads every holding page by page, so more than 5,000 holdings still works.</summary>
        private static System.Collections.Generic.IEnumerable<Entity> HoldingsOf(IOrganizationService service, Guid securityId)
        {
            var query = new QueryExpression(HoldingSchema.EntityName)
            {
                ColumnSet = new ColumnSet(HoldingSchema.Client, HoldingSchema.Units),
                PageInfo = new PagingInfo { Count = PageSize, PageNumber = 1 }
            };
            query.Criteria.AddCondition(HoldingSchema.Security, ConditionOperator.Equal, securityId);
            query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0); // active holdings only
            query.AddOrder(HoldingSchema.Id, OrderType.Ascending);

            while (true)
            {
                var page = service.RetrieveMultiple(query);
                foreach (var holding in page.Entities) yield return holding;
                if (!page.MoreRecords) yield break;

                query.PageInfo.PageNumber++;
                query.PageInfo.PagingCookie = page.PagingCookie;
            }
        }
    }
}
