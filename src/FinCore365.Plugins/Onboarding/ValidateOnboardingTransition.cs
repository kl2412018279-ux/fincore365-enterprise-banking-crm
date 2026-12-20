using System;
using FinCore365.Plugins.Domain;
using Microsoft.Xrm.Sdk;

namespace FinCore365.Plugins.Onboarding
{
    /// <summary>
    /// New applications start at the first stage, and later moves must follow OnboardingStageRules.
    ///
    /// Registration (both steps synchronous, stage 20 PreOperation, table fc_onboardingapplication):
    ///   Create
    ///   Update - filtering column: fc_stage
    ///            pre-image "PreImage" with fc_stage and fc_rejectionreason
    /// </summary>
    public sealed class ValidateOnboardingTransition : PluginBase
    {
        public const string EntityName = "fc_onboardingapplication";
        public const string Stage = "fc_stage";
        public const string RejectionReason = "fc_rejectionreason";
        public const string PreImageAlias = "PreImage";

        protected override void ExecutePlugin(LocalPluginContext local)
        {
            var target = local.GetTarget(EntityName);
            if (target == null) return;

            if (local.Context.MessageName == Messages.Create)
            {
                StartAtFirstStage(target);
                return;
            }

            if (!target.Contains(Stage)) return;

            var before = local.GetPreImage(PreImageAlias);
            var oldStage = before?.GetAttributeValue<OptionSetValue>(Stage);
            if (oldStage == null)
            {
                throw new InvalidOperationException($"The '{PreImageAlias}' pre-image has no {Stage} value.");
            }

            var newStage = target.GetAttributeValue<OptionSetValue>(Stage);
            if (newStage == null)
            {
                throw new InvalidPluginExecutionException("Select an onboarding stage.");
            }

            // The reason may be in this save, or may already be on the record.
            var reason = target.Contains(RejectionReason)
                ? target.GetAttributeValue<string>(RejectionReason)
                : before.GetAttributeValue<string>(RejectionReason);

            var problem = OnboardingStageRules.Check(
                (OnboardingStage)oldStage.Value, (OnboardingStage)newStage.Value, reason);

            if (problem != null) throw new InvalidPluginExecutionException(problem);
        }

        private static void StartAtFirstStage(Entity target)
        {
            var stage = target.GetAttributeValue<OptionSetValue>(Stage);
            if (stage == null)
            {
                // PreOperation runs before the write, so this is saved without a second update.
                target[Stage] = new OptionSetValue((int)OnboardingStage.ApplicationReceived);
            }
            else if (stage.Value != (int)OnboardingStage.ApplicationReceived)
            {
                throw new InvalidPluginExecutionException("New applications must start at Application received.");
            }
        }
    }
}
