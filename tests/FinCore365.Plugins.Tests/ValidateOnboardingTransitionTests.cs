using System;
using FinCore365.Plugins.Domain;
using FinCore365.Plugins.Onboarding;
using FinCore365.Plugins.Tests.Fakes;
using Microsoft.Xrm.Sdk;
using Xunit;

namespace FinCore365.Plugins.Tests
{
    public class ValidateOnboardingTransitionTests
    {
        private static Entity Application(OnboardingStage? stage = null, string reason = null)
        {
            var application = new Entity("fc_onboardingapplication", Guid.NewGuid());
            if (stage != null) application["fc_stage"] = new OptionSetValue((int)stage.Value);
            if (reason != null) application["fc_rejectionreason"] = reason;
            return application;
        }

        private static void Run(string message, Entity target, Entity before = null) =>
            FakePluginHost.For(message, 20, target, before).Run(new ValidateOnboardingTransition());

        private static string RejectionFrom(string message, Entity target, Entity before = null) =>
            Assert.Throws<InvalidPluginExecutionException>(() => Run(message, target, before)).Message;

        [Fact]
        public void New_application_gets_the_first_stage()
        {
            var target = Application();
            Run("Create", target);
            Assert.True(target.GetAttributeValue<OptionSetValue>("fc_stage").Value == (int)OnboardingStage.ApplicationReceived);
        }

        [Fact]
        public void New_application_cannot_start_at_approval() =>
            Assert.Contains("must start", RejectionFrom("Create", Application(OnboardingStage.Approval)));

        [Fact]
        public void Next_stage_is_allowed() =>
            Run("Update", Application(OnboardingStage.InitialReview), Application(OnboardingStage.ApplicationReceived));

        [Fact]
        public void Skipping_a_stage_is_blocked() =>
            Assert.Contains("one stage at a time",
                RejectionFrom("Update", Application(OnboardingStage.Approval), Application(OnboardingStage.InitialReview)));

        [Fact]
        public void Reason_already_on_the_record_is_used() =>
            Run("Update", Application(OnboardingStage.Rejected), Application(OnboardingStage.RiskAssessment, "Ownership unclear"));

        [Fact]
        public void Clearing_the_reason_while_rejecting_is_blocked() =>
            Assert.Contains("rejection reason",
                RejectionFrom("Update", Application(OnboardingStage.Rejected, ""), Application(OnboardingStage.RiskAssessment, "Ownership unclear")));

        [Fact]
        public void Saving_other_columns_is_ignored() => Run("Update", Application());

        [Fact]
        public void Missing_preimage_fails_safely() =>
            Assert.Contains("Contact your administrator", RejectionFrom("Update", Application(OnboardingStage.InitialReview)));
    }
}
