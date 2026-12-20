using System;
using System.Linq;
using FinCore365.Plugins.Accounts;
using FinCore365.Plugins.Tests.Fakes;
using Microsoft.Xrm.Sdk;
using Xunit;

namespace FinCore365.Plugins.Tests
{
    public class ValidateClientRegistrationTests
    {
        private const string ValidLei = "FINCORETESTCLIENT003";
        private const string OtherValidLei = "FINCORETESTCLIENT197";

        private static Entity Client(string name = "Northbridge Test Fund", string lei = ValidLei)
        {
            var account = new Entity("account");
            account["name"] = name;
            account["fc_lei"] = lei;
            account["fc_clienttype"] = new OptionSetValue(100000000);
            return account;
        }

        private static string RejectionFrom(FakePluginHost host) =>
            Assert.Throws<InvalidPluginExecutionException>(() => host.Run(new ValidateClientRegistration())).Message;

        [Fact]
        public void Create_with_valid_details_is_allowed()
        {
            var host = FakePluginHost.For("Create", 10, Client());
            host.Run(new ValidateClientRegistration());
            Assert.Single(host.Service.Queries);
        }

        [Fact]
        public void Create_without_name_is_rejected() =>
            Assert.Contains("legal name", RejectionFrom(FakePluginHost.For("Create", 10, Client(name: "  "))));

        [Fact]
        public void Create_with_invalid_lei_is_rejected() =>
            Assert.Contains("valid 20-character", RejectionFrom(FakePluginHost.For("Create", 10, Client(lei: "FINCORETESTCLIENT004"))));

        [Fact]
        public void Duplicate_lei_is_rejected_using_system_access()
        {
            var host = FakePluginHost.For("Create", 10, Client());
            host.Service.OnQuery = q =>
            {
                var found = new EntityCollection();
                found.Entities.Add(new Entity("account", Guid.NewGuid()));
                return found;
            };
            Assert.Contains("already registered", RejectionFrom(host));
            Assert.Null(host.LastServiceUserId); // null = SYSTEM
        }

        [Fact]
        public void Account_without_client_type_is_ignored()
        {
            var host = FakePluginHost.For("Create", 10, new Entity("account"));
            host.Run(new ValidateClientRegistration());
            Assert.Empty(host.Service.Queries);
        }

        [Fact]
        public void Update_of_one_column_uses_the_preimage_and_excludes_itself()
        {
            var target = new Entity("account", Guid.NewGuid());
            target["fc_lei"] = OtherValidLei;
            var host = FakePluginHost.For("Update", 10, target, Client());

            host.Run(new ValidateClientRegistration());

            var conditions = Assert.Single(host.Service.Queries).Criteria.Conditions;
            Assert.Contains(conditions, c => c.AttributeName == "fc_lei" && (string)c.Values.Single() == OtherValidLei);
            Assert.Contains(conditions, c => c.AttributeName == "accountid" && (Guid)c.Values.Single() == target.Id);
        }

        [Fact]
        public void Update_that_clears_the_lei_is_rejected()
        {
            var target = new Entity("account", Guid.NewGuid());
            target["fc_lei"] = null;
            Assert.Contains("valid 20-character", RejectionFrom(FakePluginHost.For("Update", 10, target, Client())));
        }

        [Fact]
        public void Missing_preimage_fails_safely_and_is_traced()
        {
            var host = FakePluginHost.For("Update", 10, new Entity("account", Guid.NewGuid()));
            Assert.Contains("Contact your administrator", RejectionFrom(host));
            Assert.Contains(host.TraceLog, line => line.Contains("missing the 'PreImage'"));
        }
    }
}
