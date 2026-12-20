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

    public static class Messages
    {
        public const string Create = "Create";
        public const string Update = "Update";
    }
}
