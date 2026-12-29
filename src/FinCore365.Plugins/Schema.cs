namespace FinCore365.Plugins
{
    /// <summary>Logical names in one place, so a typo fails once and not in ten plugins.</summary>
    public static class AccountSchema
    {
        public const string EntityName = "account";
        public const string Id = "accountid";
        public const string Name = "name";

        /// <summary>Custom choice column. Empty means "not a FinCore client", so our rules skip it.</summary>
        public const string ClientType = "fc_clienttype";

        /// <summary>Custom text column holding the 20-character Legal Entity Identifier.</summary>
        public const string Lei = "fc_lei";
    }

    /// <summary>A share, bond or fund unit that clients hold in custody.</summary>
    public static class SecuritySchema
    {
        public const string EntityName = "fc_security";
        public const string Id = "fc_securityid";
        public const string Name = "fc_name";

        /// <summary>12-character International Securities Identification Number (ISO 6166).</summary>
        public const string Isin = "fc_isin";
    }

    /// <summary>
    /// Standing Settlement Instruction: the bank account a client's cash and securities are sent to.
    /// Changing it is a classic fraud route, so it needs a second person's approval.
    /// </summary>
    public static class SettlementInstructionSchema
    {
        public const string EntityName = "fc_settlementinstruction";
        public const string Id = "fc_settlementinstructionid";
        public const string Status = "fc_status";
        public const string Bic = "fc_bic";
        public const string AccountNumber = "fc_accountnumber";
        public const string Currency = "fc_currency";
        public const string ApprovedBy = "fc_approvedby";
        public const string ApprovedOn = "fc_approvedon";
        public const string CreatedBy = "createdby";

        public const int StatusDraft = 100000000;
        public const int StatusPendingApproval = 100000001;
        public const int StatusApproved = 100000002;
        public const int StatusRejected = 100000003;
    }

    /// <summary>An event announced by an issuer, such as a cash dividend.</summary>
    public static class CorporateActionSchema
    {
        public const string EntityName = "fc_corporateaction";
        public const string Id = "fc_corporateactionid";
        public const string Security = "fc_securityid";
        public const string RecordDate = "fc_recorddate";
        public const string RatePerUnit = "fc_rateperunit";
        public const string WithholdingTaxPercent = "fc_withholdingtaxpercent";
        public const string Status = "fc_status";

        /// <summary>Written first by the Custom API to lock the row against a second, simultaneous run.</summary>
        public const string CalculationRequestedOn = "fc_calculationrequestedon";

        public const int StatusAnnounced = 100000000;
        public const int StatusEntitlementsCalculated = 100000001;
    }

    /// <summary>How many units of a security a client holds in custody.</summary>
    public static class HoldingSchema
    {
        public const string EntityName = "fc_holding";
        public const string Id = "fc_holdingid";
        public const string Client = "fc_accountid";
        public const string Security = "fc_securityid";
        public const string Units = "fc_units";
    }

    /// <summary>What one client is owed from one corporate action.</summary>
    public static class EntitlementSchema
    {
        public const string EntityName = "fc_entitlement";
        public const string CorporateAction = "fc_corporateactionid";
        public const string Holding = "fc_holdingid";
        public const string Client = "fc_accountid";
        public const string Units = "fc_units";
        public const string GrossAmount = "fc_grossamount";
        public const string TaxAmount = "fc_taxamount";
        public const string NetAmount = "fc_netamount";
    }

    /// <summary>Bound Custom API on fc_corporateaction.</summary>
    public static class CalculateEntitlementsApi
    {
        public const string Name = "fc_CalculateEntitlements";
        public const string OutputCount = "EntitlementCount";
        public const string OutputTotalNet = "TotalNetAmount";
    }

    public static class Messages
    {
        public const string Create = "Create";
        public const string Update = "Update";
    }
}
