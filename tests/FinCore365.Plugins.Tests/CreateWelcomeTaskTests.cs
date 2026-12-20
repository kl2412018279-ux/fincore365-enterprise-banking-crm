using System;
using FinCore365.Plugins.Domain;
using FinCore365.Plugins.Onboarding;
using FinCore365.Plugins.Tests.Fakes;
using Microsoft.Xrm.Sdk;
using Xunit;

namespace FinCore365.Plugins.Tests
{
    public class CreateWelcomeTaskTests
    {
        private static readonly Guid OwnerId = Guid.NewGuid();

        private static Entity Application(OnboardingStage stage)
        {
            var application = new Entity("fc_onboardingapplication", Guid.NewGuid());
            application["fc_stage"] = new OptionSetValue((int)stage);
            application["ownerid"] = new EntityReference("systemuser", OwnerId);
            return application;
        }

        private static FakePluginHost Run(OnboardingStage from, OnboardingStage to)
        {
            var host = FakePluginHost.For("Update", 40, Application(to), Application(from));
            host.Context.OperationCreatedOn = new DateTime(2026, 1, 5, 9, 0, 0, DateTimeKind.Utc);
            host.Run(new CreateWelcomeTask());
            return host;
        }

        [Fact]
        public void Activation_creates_one_task_for_the_owner()
        {
            var host = Run(OnboardingStage.Approval, OnboardingStage.AccountActivation);

            var task = Assert.Single(host.Service.Created);
            Assert.True(task.LogicalName == "task");
            Assert.True(task.GetAttributeValue<EntityReference>("ownerid").Id == OwnerId);
            Assert.True(task.GetAttributeValue<EntityReference>("regardingobjectid").Id == host.Context.PrimaryEntityId);
        }

        [Fact]
        public void Task_is_due_in_seven_days()
        {
            var host = Run(OnboardingStage.Approval, OnboardingStage.AccountActivation);
            var due = Assert.Single(host.Service.Created).GetAttributeValue<DateTime>("scheduledend");
            Assert.True(due == new DateTime(2026, 1, 12, 9, 0, 0, DateTimeKind.Utc));
        }

        [Fact]
        public void Other_stages_create_nothing() =>
            Assert.Empty(Run(OnboardingStage.RiskAssessment, OnboardingStage.Approval).Service.Created);

        [Fact]
        public void Saving_an_active_application_again_creates_nothing() =>
            Assert.Empty(Run(OnboardingStage.AccountActivation, OnboardingStage.AccountActivation).Service.Created);
    }
}
