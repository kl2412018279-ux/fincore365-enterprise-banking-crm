using System;
using System.Linq;
using FinCore365.Plugins;
using FinCore365.Plugins.AssetServicing;
using FinCore365.Plugins.Tests.Fakes;
using Microsoft.Xrm.Sdk;
using Xunit;

namespace FinCore365.Plugins.Tests
{
    public class ValidateSecurityTests
    {
        private static Entity Security(string isin)
        {
            var security = new Entity("fc_security");
            security["fc_isin"] = isin;
            return security;
        }

        [Fact]
        public void Valid_isin_is_saved_in_upper_case()
        {
            var target = Security(" us0378331005 ");
            var host = FakePluginHost.For("Create", 10, target);
            host.Run(new ValidateSecurity());
            Assert.Equal("US0378331005", target["fc_isin"]);
        }

        [Fact]
        public void Invalid_isin_is_rejected()
        {
            var host = FakePluginHost.For("Create", 10, Security("US0378331006"));
            var error = Assert.Throws<InvalidPluginExecutionException>(() => host.Run(new ValidateSecurity()));
            Assert.Contains("valid 12-character ISIN", error.Message);
        }

        [Fact]
        public void Duplicate_isin_is_rejected()
        {
            var host = FakePluginHost.For("Create", 10, Security("US0378331005"));
            host.Service.OnQuery = q =>
            {
                var found = new EntityCollection();
                found.Entities.Add(new Entity("fc_security", Guid.NewGuid()));
                return found;
            };
            var error = Assert.Throws<InvalidPluginExecutionException>(() => host.Run(new ValidateSecurity()));
            Assert.Contains("already exists", error.Message);
        }

        [Fact]
        public void Update_without_isin_change_is_not_checked()
        {
            var target = new Entity("fc_security", Guid.NewGuid());
            target["fc_name"] = "Renamed";
            var host = FakePluginHost.For("Update", 10, target);
            host.Run(new ValidateSecurity());
            Assert.Empty(host.Service.Queries);
        }
    }

    public class ValidateSettlementInstructionTests
    {
        private static readonly Guid Maker = Guid.NewGuid();
        private static readonly Guid Checker = Guid.NewGuid();

        private static Entity Saved(int status)
        {
            var before = new Entity("fc_settlementinstruction", Guid.NewGuid());
            before["fc_status"] = new OptionSetValue(status);
            before["createdby"] = new EntityReference("systemuser", Maker);
            before["fc_bic"] = "MBBEMYKL";
            before["fc_accountnumber"] = "514012345678";
            before["fc_currency"] = "MYR";
            return before;
        }

        private static FakePluginHost UpdateBy(Guid user, Entity before, Action<Entity> change)
        {
            var target = new Entity("fc_settlementinstruction", before.Id);
            change(target);
            var host = FakePluginHost.For("Update", 20, target, before);
            host.Context.InitiatingUserId = user;
            return host;
        }

        private static string RejectionFrom(FakePluginHost host) =>
            Assert.Throws<InvalidPluginExecutionException>(() => host.Run(new ValidateSettlementInstruction())).Message;

        [Fact]
        public void Approval_by_a_second_person_is_stamped()
        {
            var host = UpdateBy(Checker, Saved(SettlementInstructionSchema.StatusPendingApproval),
                t => t["fc_status"] = new OptionSetValue(SettlementInstructionSchema.StatusApproved));
            host.Run(new ValidateSettlementInstruction());

            var target = (Entity)host.Context.InputParameters["Target"];
            Assert.Equal(Checker, target.GetAttributeValue<EntityReference>("fc_approvedby").Id);
            Assert.True(target.Contains("fc_approvedon"));
        }

        [Fact]
        public void Self_approval_is_rejected() =>
            Assert.Contains("another person must approve",
                RejectionFrom(UpdateBy(Maker, Saved(SettlementInstructionSchema.StatusPendingApproval),
                    t => t["fc_status"] = new OptionSetValue(SettlementInstructionSchema.StatusApproved))));

        [Fact]
        public void New_bank_account_on_an_approved_instruction_goes_back_to_pending()
        {
            var host = UpdateBy(Maker, Saved(SettlementInstructionSchema.StatusApproved),
                t => t["fc_accountnumber"] = "999988887777");
            host.Run(new ValidateSettlementInstruction());

            var target = (Entity)host.Context.InputParameters["Target"];
            Assert.Equal(SettlementInstructionSchema.StatusPendingApproval,
                target.GetAttributeValue<OptionSetValue>("fc_status").Value);
            Assert.Null(target["fc_approvedby"]);
        }

        [Fact]
        public void Same_account_number_typed_again_is_not_a_change()
        {
            var host = UpdateBy(Maker, Saved(SettlementInstructionSchema.StatusApproved),
                t => t["fc_accountnumber"] = " 514012345678 ");
            host.Run(new ValidateSettlementInstruction());

            var target = (Entity)host.Context.InputParameters["Target"];
            Assert.False(target.Contains("fc_status"));
        }

        [Fact]
        public void Typing_an_approver_by_hand_is_rejected() =>
            Assert.Contains("filled in automatically",
                RejectionFrom(UpdateBy(Maker, Saved(SettlementInstructionSchema.StatusDraft),
                    t => t["fc_approvedby"] = new EntityReference("systemuser", Checker))));

        [Fact]
        public void Invalid_bic_is_rejected() =>
            Assert.Contains("valid SWIFT BIC",
                RejectionFrom(UpdateBy(Maker, Saved(SettlementInstructionSchema.StatusDraft),
                    t => t["fc_bic"] = "MBBE12KL")));

        [Fact]
        public void New_instruction_cannot_be_created_as_approved()
        {
            var target = new Entity("fc_settlementinstruction");
            target["fc_bic"] = "MBBEMYKL";
            target["fc_status"] = new OptionSetValue(SettlementInstructionSchema.StatusApproved);
            Assert.Contains("must start as Draft",
                RejectionFrom(FakePluginHost.For("Create", 20, target)));
        }

        [Fact]
        public void Approval_fails_closed_when_the_creator_is_unknown()
        {
            var before = Saved(SettlementInstructionSchema.StatusPendingApproval);
            before.Attributes.Remove("createdby");
            var host = UpdateBy(Checker, before,
                t => t["fc_status"] = new OptionSetValue(SettlementInstructionSchema.StatusApproved));
            Assert.Contains("could not process", RejectionFrom(host));
        }

        [Fact]
        public void Moving_off_approved_clears_the_old_approval_stamp()
        {
            var host = UpdateBy(Checker, Saved(SettlementInstructionSchema.StatusApproved),
                t => t["fc_status"] = new OptionSetValue(SettlementInstructionSchema.StatusRejected));
            host.Run(new ValidateSettlementInstruction());

            var target = (Entity)host.Context.InputParameters["Target"];
            Assert.Null(target["fc_approvedby"]);
            Assert.Null(target["fc_approvedon"]);
        }

        [Fact]
        public void Missing_pre_image_fails_loudly()
        {
            var target = new Entity("fc_settlementinstruction", Guid.NewGuid());
            target["fc_accountnumber"] = "1";
            var host = FakePluginHost.For("Update", 20, target);
            // Unexpected errors reach the user as a safe, generic message.
            Assert.Contains("could not process", RejectionFrom(host));
        }
    }

    public class CalculateEntitlementsTests
    {
        private static readonly Guid ActionId = Guid.NewGuid();
        private static readonly Guid SecurityId = Guid.NewGuid();

        private static Entity Action(int status, DateTime recordDate)
        {
            var action = new Entity("fc_corporateaction", ActionId);
            action["fc_securityid"] = new EntityReference("fc_security", SecurityId);
            action["fc_recorddate"] = recordDate;
            action["fc_rateperunit"] = 0.125m;
            action["fc_withholdingtaxpercent"] = 15m;
            action["fc_status"] = new OptionSetValue(status);
            return action;
        }

        private static Entity Holding(decimal units)
        {
            var holding = new Entity("fc_holding", Guid.NewGuid());
            holding["fc_accountid"] = new EntityReference("account", Guid.NewGuid());
            holding["fc_units"] = units;
            return holding;
        }

        private static FakePluginHost HostFor(Entity action, params Entity[] holdings)
        {
            var host = new FakePluginHost();
            host.Context.MessageName = "fc_CalculateEntitlements";
            host.Context.Stage = 30;
            host.Context.PrimaryEntityName = "fc_corporateaction";
            host.Context.PrimaryEntityId = ActionId;
            host.Context.InputParameters["Target"] = new EntityReference("fc_corporateaction", ActionId);
            host.Service.OnRetrieve = (name, id) => action;
            host.Service.AllowUpdates = true;
            host.Service.OnQuery = q =>
            {
                var page = new EntityCollection();
                foreach (var h in holdings) page.Entities.Add(h);
                return page;
            };
            return host;
        }

        [Fact]
        public void Creates_one_entitlement_per_holding_and_returns_the_totals()
        {
            var host = HostFor(Action(CorporateActionSchema.StatusAnnounced, DateTime.UtcNow.AddDays(-1)),
                Holding(1000m), Holding(2000m), Holding(0m));
            host.Run(new CalculateEntitlements());

            Assert.Equal(2, host.Service.Created.Count); // the zero holding is skipped
            Assert.Equal(106.25m, host.Service.Created[0].GetAttributeValue<decimal>("fc_netamount"));
            Assert.Equal(2, host.Context.OutputParameters["EntitlementCount"]);
            Assert.Equal(318.75m, host.Context.OutputParameters["TotalNetAmount"]); // 106.25 + 212.50
            Assert.Equal(2, host.Service.Updated.Count); // the row lock, then the status
            Assert.Equal(CorporateActionSchema.StatusEntitlementsCalculated,
                host.Service.Updated.Last().GetAttributeValue<OptionSetValue>("fc_status").Value);
            Assert.Null(host.LastServiceUserId); // runs as SYSTEM
        }

        [Fact]
        public void Running_twice_is_refused_so_clients_are_not_paid_twice()
        {
            var host = HostFor(Action(CorporateActionSchema.StatusEntitlementsCalculated, DateTime.UtcNow.AddDays(-1)),
                Holding(1000m));
            var error = Assert.Throws<InvalidPluginExecutionException>(() => host.Run(new CalculateEntitlements()));
            Assert.Contains("only be calculated once", error.Message);
            Assert.Empty(host.Service.Created);
        }

        [Fact]
        public void Calculating_before_the_record_date_is_refused()
        {
            var host = HostFor(Action(CorporateActionSchema.StatusAnnounced, DateTime.UtcNow.AddDays(5)),
                Holding(1000m));
            var error = Assert.Throws<InvalidPluginExecutionException>(() => host.Run(new CalculateEntitlements()));
            Assert.Contains("record date", error.Message);
            Assert.Empty(host.Service.Created);
        }

        [Fact]
        public void Locks_the_corporate_action_before_reading_its_status()
        {
            var action = Action(CorporateActionSchema.StatusAnnounced, DateTime.UtcNow.AddDays(-1));
            var host = HostFor(action, Holding(1000m));
            var updatesBeforeRead = -1;
            host.Service.OnRetrieve = (name, id) =>
            {
                updatesBeforeRead = host.Service.Updated.Count;
                return action;
            };
            host.Run(new CalculateEntitlements());

            Assert.Equal(1, updatesBeforeRead);
            var lockWrite = host.Service.Updated.First();
            Assert.Equal(ActionId, lockWrite.Id);
            Assert.True(lockWrite.Contains("fc_calculationrequestedon"));
            Assert.False(lockWrite.Contains("fc_status"));
        }

        [Fact]
        public void Reads_holdings_page_by_page()
        {
            var host = HostFor(Action(CorporateActionSchema.StatusAnnounced, DateTime.UtcNow.AddDays(-1)));
            var calls = 0;
            host.Service.OnQuery = q =>
            {
                calls++;
                var page = new EntityCollection { MoreRecords = calls == 1, PagingCookie = "cookie" };
                page.Entities.Add(Holding(1000m));
                return page;
            };
            host.Run(new CalculateEntitlements());

            Assert.Equal(2, calls);
            Assert.Equal(2, host.Service.Created.Count);
            Assert.Equal(2, host.Service.Queries.Last().PageInfo.PageNumber);
        }
    }
}
