using System;
using FinCore365.Plugins;
using FinCore365.Plugins.Domain;
using Xunit;

namespace FinCore365.Plugins.Tests
{
    public class IsinTests
    {
        [Theory]
        [InlineData("US0378331005")]   // well-known US equity ISIN
        [InlineData("US5949181045")]
        [InlineData("GB0002634946")]
        [InlineData("AU0000XVGZA3")]   // letters inside the code
        [InlineData("MYL1155OO000")]   // Malaysian format with letters
        [InlineData(" us0378331005 ")] // spaces and lower case are normalised
        public void Valid_isins_pass(string isin) => Assert.True(Isin.IsValid(isin));

        [Theory]
        [InlineData("US0378331006")]  // wrong check digit
        [InlineData("US0378331050")]  // two digits swapped
        [InlineData("US037833100")]   // too short
        [InlineData("120378331005")]  // country code must be letters
        [InlineData("US037833100X")]  // check digit must be a digit
        [InlineData("US03783-1005")]  // symbol
        [InlineData("")]
        [InlineData(null)]
        public void Invalid_isins_fail(string isin) => Assert.False(Isin.IsValid(isin));
    }

    public class BicTests
    {
        [Theory]
        [InlineData("MBBEMYKL")]     // 8 characters
        [InlineData("MBBEMYKLXXX")]  // 11 characters with branch
        [InlineData("deutdeff500")]  // lower case is normalised
        public void Valid_bics_pass(string bic) => Assert.True(Bic.IsValid(bic));

        [Theory]
        [InlineData("MBBEMYK")]      // too short
        [InlineData("MBBEMYKLXX")]   // 10 characters
        [InlineData("MBB1MYKL")]     // bank code must be letters
        [InlineData("MBBE12KL")]     // country must be letters
        [InlineData(null)]
        public void Invalid_bics_fail(string bic) => Assert.False(Bic.IsValid(bic));
    }

    public class EntitlementCalculatorTests
    {
        [Theory]
        [InlineData("1000", "0.125", "15", "125.00", "18.75", "106.25")]
        [InlineData("333", "0.015", "0", "5.00", "0.00", "5.00")]     // 4.995 rounds half away from zero
        [InlineData("2500", "0.0475", "24", "118.75", "28.50", "90.25")]
        public void Amounts_are_rounded_to_cents_and_net_equals_gross_minus_tax(
            string units, string rate, string tax, string gross, string taxAmount, string net)
        {
            var result = EntitlementCalculator.Calculate(decimal.Parse(units), decimal.Parse(rate), decimal.Parse(tax));
            Assert.Equal(decimal.Parse(gross), result.Gross);
            Assert.Equal(decimal.Parse(taxAmount), result.Tax);
            Assert.Equal(decimal.Parse(net), result.Net);
        }

        [Theory]
        [InlineData("0", "0.10", "0")]
        [InlineData("100", "0", "0")]
        [InlineData("100", "0.10", "-1")]
        [InlineData("100", "0.10", "101")]
        public void Impossible_inputs_are_refused(string units, string rate, string tax) =>
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                EntitlementCalculator.Calculate(decimal.Parse(units), decimal.Parse(rate), decimal.Parse(tax)));
    }

    public class SettlementApprovalRulesTests
    {
        private const int Draft = SettlementInstructionSchema.StatusDraft;
        private const int Pending = SettlementInstructionSchema.StatusPendingApproval;
        private const int Approved = SettlementInstructionSchema.StatusApproved;
        private static readonly Guid Maker = Guid.NewGuid();
        private static readonly Guid Checker = Guid.NewGuid();

        [Fact]
        public void A_second_person_can_approve_a_pending_instruction() =>
            Assert.Equal(ApprovalDecision.StampApproval,
                SettlementApprovalRules.Decide(Pending, Approved, false, Maker, Checker));

        [Fact]
        public void The_creator_cannot_approve_their_own_instruction() =>
            Assert.Equal(ApprovalDecision.RejectSelfApproval,
                SettlementApprovalRules.Decide(Pending, Approved, false, Maker, Maker));

        [Fact]
        public void A_draft_cannot_jump_straight_to_approved() =>
            Assert.Equal(ApprovalDecision.RejectNotSubmitted,
                SettlementApprovalRules.Decide(Draft, Approved, false, Maker, Checker));

        [Fact]
        public void Approving_and_editing_in_one_save_is_refused() =>
            Assert.Equal(ApprovalDecision.RejectEditWhileApproving,
                SettlementApprovalRules.Decide(Pending, Approved, true, Maker, Checker));

        [Fact]
        public void Changing_bank_details_of_an_approved_instruction_resets_it() =>
            Assert.Equal(ApprovalDecision.ResetToPending,
                SettlementApprovalRules.Decide(Approved, null, true, Maker, Checker));

        [Fact]
        public void Editing_a_draft_needs_no_approval() =>
            Assert.Equal(ApprovalDecision.Allow,
                SettlementApprovalRules.Decide(Draft, null, true, Maker, Maker));
    }
}
