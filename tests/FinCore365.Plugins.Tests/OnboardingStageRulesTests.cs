using FinCore365.Plugins.Domain;
using Xunit;

namespace FinCore365.Plugins.Tests
{
    public class OnboardingStageRulesTests
    {
        [Theory]
        [InlineData(OnboardingStage.ApplicationReceived, OnboardingStage.InitialReview)]
        [InlineData(OnboardingStage.Approval, OnboardingStage.AccountActivation)]
        [InlineData(OnboardingStage.RiskAssessment, OnboardingStage.ComplianceAssessment)]
        [InlineData(OnboardingStage.InitialReview, OnboardingStage.InitialReview)]
        public void Allowed_moves(OnboardingStage from, OnboardingStage to) =>
            Assert.Null(OnboardingStageRules.Check(from, to, null));

        [Theory]
        [InlineData(OnboardingStage.ApplicationReceived, OnboardingStage.Approval)]
        [InlineData(OnboardingStage.RiskAssessment, OnboardingStage.InitialReview)]
        public void Skipping_stages_is_blocked(OnboardingStage from, OnboardingStage to) =>
            Assert.Contains("one stage at a time", OnboardingStageRules.Check(from, to, null));

        [Theory]
        [InlineData(OnboardingStage.Approval)]
        [InlineData(OnboardingStage.Rejected)]
        public void Active_account_is_final(OnboardingStage to) =>
            Assert.Contains("already active", OnboardingStageRules.Check(OnboardingStage.AccountActivation, to, "Any reason"));

        [Fact]
        public void Rejected_is_final() =>
            Assert.Contains("was rejected", OnboardingStageRules.Check(OnboardingStage.Rejected, OnboardingStage.InitialReview, null));

        [Fact]
        public void Rejecting_with_a_reason_is_allowed() =>
            Assert.Null(OnboardingStageRules.Check(OnboardingStage.RiskAssessment, OnboardingStage.Rejected, "Incomplete ownership records"));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Rejecting_without_a_reason_is_blocked(string reason) =>
            Assert.Equal("Enter a rejection reason.", OnboardingStageRules.Check(OnboardingStage.RiskAssessment, OnboardingStage.Rejected, reason));
    }
}
