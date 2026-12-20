using System;
using FinCore365.Plugins.Accounts;
using FinCore365.Plugins.Domain;
using FinCore365.Plugins.Tests.Fakes;
using Microsoft.Xrm.Sdk;
using Xunit;

namespace FinCore365.Plugins.Tests
{
    public class ClientRiskTests
    {
        [Theory]
        [InlineData(CountryRisk.Low, false, false, 0)]
        [InlineData(CountryRisk.Medium, false, false, 20)]
        [InlineData(CountryRisk.Low, true, false, 30)]
        [InlineData(CountryRisk.Low, false, true, 30)]
        [InlineData(CountryRisk.High, true, true, 100)]
        [InlineData(null, false, false, 40)]
        public void Score_adds_up(CountryRisk? country, bool complex, bool exposed, int expected) =>
            Assert.True(ClientRisk.Score(country, complex, exposed) == expected);

        [Theory]
        [InlineData(29, RiskRating.Low)]
        [InlineData(30, RiskRating.Medium)]
        [InlineData(59, RiskRating.Medium)]
        [InlineData(60, RiskRating.High)]
        public void Rating_changes_at_the_limits(int score, RiskRating expected) =>
            Assert.True(ClientRisk.Rate(score) == expected);

        [Fact]
        public void Typed_in_score_is_replaced()
        {
            var client = new Entity("account");
            client["fc_clienttype"] = new OptionSetValue(100000000);
            client["fc_countryrisk"] = new OptionSetValue((int)CountryRisk.High);
            client["fc_complexownership"] = true;
            client["fc_riskscore"] = 1;

            FakePluginHost.For("Create", 20, client).Run(new CalculateClientRisk());

            Assert.True(client.GetAttributeValue<int>("fc_riskscore") == 70);
            Assert.True(client.GetAttributeValue<OptionSetValue>("fc_riskrating").Value == (int)RiskRating.High);
        }

        [Fact]
        public void Update_keeps_the_answers_already_saved()
        {
            var before = new Entity("account");
            before["fc_clienttype"] = new OptionSetValue(100000000);
            before["fc_countryrisk"] = new OptionSetValue((int)CountryRisk.Medium);
            var target = new Entity("account", Guid.NewGuid());
            target["fc_complexownership"] = true;

            FakePluginHost.For("Update", 20, target, before).Run(new CalculateClientRisk());

            Assert.True(target.GetAttributeValue<int>("fc_riskscore") == 50);
        }

        [Fact]
        public void Account_that_is_not_a_client_gets_no_score()
        {
            var account = new Entity("account");
            FakePluginHost.For("Create", 20, account).Run(new CalculateClientRisk());
            Assert.False(account.Contains("fc_riskscore"));
        }
    }
}
