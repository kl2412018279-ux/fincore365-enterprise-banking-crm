using System;
using FinCore365.Plugins.Domain;
using Microsoft.Xrm.Sdk;

namespace FinCore365.Plugins.Onboarding
{
    /// <summary>
    /// Creates a welcome call task when an application reaches Account activation.
    ///
    /// Registration (synchronous, stage 40 PostOperation, table fc_onboardingapplication):
    ///   Update - filtering column: fc_stage
    ///            pre-image "PreImage" with fc_stage and ownerid
    /// The table must have activities enabled, so a task can be linked to it.
    /// </summary>
    public sealed class CreateWelcomeTask : PluginBase
    {
        public const string PreImageAlias = "PreImage";
        public const int DaysToComplete = 7;

        protected override void ExecutePlugin(LocalPluginContext local)
        {
            var target = local.GetTarget(ValidateOnboardingTransition.EntityName);
            if (target == null || !IsActivated(target)) return;

            var before = local.GetPreImage(PreImageAlias);
            if (before == null)
            {
                throw new InvalidOperationException($"Update step is missing the '{PreImageAlias}' pre-image.");
            }

            // Already active before this save, so the task exists.
            if (IsActivated(before)) return;

            var task = new Entity("task");
            task["subject"] = "Welcome call with new client";
            task["description"] = "The account is active. Introduce yourself and confirm the client's contacts.";
            task["scheduledend"] = local.Context.OperationCreatedOn.AddDays(DaysToComplete);
            task["regardingobjectid"] = new EntityReference(target.LogicalName, target.Id);

            var owner = before.GetAttributeValue<EntityReference>("ownerid");
            if (owner != null) task["ownerid"] = owner;

            // SYSTEM on purpose: the person activating the account may not be allowed
            // to create tasks for the relationship manager who owns the application.
            local.CreateSystemService().Create(task);
        }

        private static bool IsActivated(Entity application)
        {
            var stage = application.GetAttributeValue<OptionSetValue>(ValidateOnboardingTransition.Stage);
            return stage != null && stage.Value == (int)OnboardingStage.AccountActivation;
        }
    }
}
