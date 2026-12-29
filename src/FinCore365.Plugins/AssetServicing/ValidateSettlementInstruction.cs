using System;
using FinCore365.Plugins.Domain;
using Microsoft.Xrm.Sdk;

namespace FinCore365.Plugins.AssetServicing
{
    /// <summary>
    /// Four-eyes control on Standing Settlement Instructions (SSIs):
    ///   - new instructions start as Draft or Pending Approval, with a valid BIC;
    ///   - only a Pending instruction can be approved, and never by the person who created it;
    ///   - the approver and time are stamped by this plugin, never typed by a user;
    ///   - changing the bank details of an approved instruction sends it back to Pending Approval.
    ///
    /// Registration (both steps synchronous, stage 20 PreOperation, table fc_settlementinstruction):
    ///   Create
    ///   Update - filtering columns: fc_status, fc_bic, fc_accountnumber, fc_currency, fc_approvedby, fc_approvedon
    ///            pre-image "PreImage" with: fc_status, createdby (required), fc_approvedby, fc_bic, fc_accountnumber, fc_currency
    /// </summary>
    public sealed class ValidateSettlementInstruction : PluginBase
    {
        public const string PreImageAlias = "PreImage";

        protected override void ExecutePlugin(LocalPluginContext local)
        {
            var target = local.GetTarget(SettlementInstructionSchema.EntityName);
            if (target == null) return;

            if (target.Contains(SettlementInstructionSchema.Bic))
            {
                var bic = Bic.Normalise(target.GetAttributeValue<string>(SettlementInstructionSchema.Bic));
                if (!Bic.IsValid(bic))
                {
                    throw new InvalidPluginExecutionException(
                        "Enter a valid SWIFT BIC of 8 or 11 characters, for example MBBEMYKL.");
                }
                target[SettlementInstructionSchema.Bic] = bic;
            }

            if (local.Context.MessageName == Messages.Create)
            {
                ValidateCreate(target);
                return;
            }

            var before = local.GetPreImage(PreImageAlias);
            if (before == null)
            {
                // Fail loudly: skipping here would silently switch the four-eyes control off.
                throw new InvalidOperationException($"Update step is missing the '{PreImageAlias}' pre-image.");
            }

            var creator = before.GetAttributeValue<EntityReference>(SettlementInstructionSchema.CreatedBy);
            if (creator == null)
            {
                // Fail closed: without the creator the four-eyes check cannot be enforced.
                throw new InvalidOperationException($"The '{PreImageAlias}' pre-image has no createdby value.");
            }

            var decision = SettlementApprovalRules.Decide(
                StatusOf(before),
                StatusOf(target),
                BankDetailsChanged(target, before),
                creator.Id,
                // InitiatingUserId is the person who started the request, even when a flow or
                // integration calls on their behalf, so it is the right identity for four-eyes.
                local.Context.InitiatingUserId);

            local.Trace($"Four-eyes decision: {decision}");

            switch (decision)
            {
                case ApprovalDecision.RejectNotSubmitted:
                    throw new InvalidPluginExecutionException(
                        "Submit the instruction for approval before approving it.");
                case ApprovalDecision.RejectSelfApproval:
                    throw new InvalidPluginExecutionException(
                        "You created this settlement instruction, so another person must approve it.");
                case ApprovalDecision.RejectEditWhileApproving:
                    throw new InvalidPluginExecutionException(
                        "Save the bank detail changes first. Approval must be a separate step.");
                case ApprovalDecision.StampApproval:
                    target[SettlementInstructionSchema.ApprovedBy] =
                        new EntityReference("systemuser", local.Context.InitiatingUserId);
                    target[SettlementInstructionSchema.ApprovedOn] = DateTime.UtcNow;
                    break;
                case ApprovalDecision.ResetToPending:
                    target[SettlementInstructionSchema.Status] =
                        new OptionSetValue(SettlementInstructionSchema.StatusPendingApproval);
                    target[SettlementInstructionSchema.ApprovedBy] = null;
                    target[SettlementInstructionSchema.ApprovedOn] = null;
                    break;
                default:
                    RejectManualApprovalStamp(target);
                    if (LeavesApproved(before, target))
                    {
                        // An instruction that is no longer approved must not show an old approver.
                        target[SettlementInstructionSchema.ApprovedBy] = null;
                        target[SettlementInstructionSchema.ApprovedOn] = null;
                    }
                    break;
            }
        }

        private static void ValidateCreate(Entity target)
        {
            var status = StatusOf(target);
            if (status != null
                && status != SettlementInstructionSchema.StatusDraft
                && status != SettlementInstructionSchema.StatusPendingApproval)
            {
                throw new InvalidPluginExecutionException(
                    "A new settlement instruction must start as Draft or Pending Approval.");
            }
            if (!Bic.IsValid(target.GetAttributeValue<string>(SettlementInstructionSchema.Bic)))
            {
                throw new InvalidPluginExecutionException("Enter the bank's SWIFT BIC.");
            }
            RejectManualApprovalStamp(target);
        }

        /// <summary>Only this plugin may write the approval stamp. Field security should also lock it.</summary>
        private static void RejectManualApprovalStamp(Entity target)
        {
            if (target.Contains(SettlementInstructionSchema.ApprovedBy)
                || target.Contains(SettlementInstructionSchema.ApprovedOn))
            {
                throw new InvalidPluginExecutionException("Approval details are filled in automatically.");
            }
        }

        private static bool LeavesApproved(Entity before, Entity target)
        {
            var requested = StatusOf(target);
            return StatusOf(before) == SettlementInstructionSchema.StatusApproved
                   && requested != null
                   && requested != SettlementInstructionSchema.StatusApproved;
        }

        private static int? StatusOf(Entity record) =>
            record.GetAttributeValue<OptionSetValue>(SettlementInstructionSchema.Status)?.Value;

        private static bool BankDetailsChanged(Entity target, Entity before)
        {
            return Changed(target, before, SettlementInstructionSchema.Bic)
                   || Changed(target, before, SettlementInstructionSchema.AccountNumber)
                   || Changed(target, before, SettlementInstructionSchema.Currency);
        }

        private static bool Changed(Entity target, Entity before, string column)
        {
            if (!target.Contains(column)) return false;
            var newValue = (target.GetAttributeValue<string>(column) ?? string.Empty).Trim();
            var oldValue = (before.GetAttributeValue<string>(column) ?? string.Empty).Trim();
            return !string.Equals(newValue, oldValue, StringComparison.OrdinalIgnoreCase);
        }
    }
}
