using System;

namespace FinCore365.Plugins.Domain
{
    public enum ApprovalDecision
    {
        /// <summary>Nothing to enforce.</summary>
        Allow,

        /// <summary>A valid approval: stamp who approved it and when.</summary>
        StampApproval,

        /// <summary>Bank details changed on an approved instruction: send it back for approval.</summary>
        ResetToPending,

        RejectNotSubmitted,
        RejectSelfApproval,
        RejectEditWhileApproving
    }

    /// <summary>
    /// Four-eyes rules for Standing Settlement Instructions. Plain values in, a decision out,
    /// so the rules are tested without Dataverse.
    /// </summary>
    public static class SettlementApprovalRules
    {
        public static ApprovalDecision Decide(
            int? statusBefore,
            int? statusRequested,
            bool bankDetailsChanged,
            Guid creatorId,
            Guid actingUserId)
        {
            var approving = statusRequested == SettlementInstructionSchema.StatusApproved
                            && statusBefore != SettlementInstructionSchema.StatusApproved;

            if (approving)
            {
                if (statusBefore != SettlementInstructionSchema.StatusPendingApproval)
                {
                    return ApprovalDecision.RejectNotSubmitted;
                }
                if (creatorId == actingUserId)
                {
                    return ApprovalDecision.RejectSelfApproval;
                }
                // The approver must approve exactly what they saw, so no edits in the same save.
                return bankDetailsChanged
                    ? ApprovalDecision.RejectEditWhileApproving
                    : ApprovalDecision.StampApproval;
            }

            var stillApproved = statusBefore == SettlementInstructionSchema.StatusApproved
                                && (statusRequested == null || statusRequested == SettlementInstructionSchema.StatusApproved);
            if (stillApproved && bankDetailsChanged)
            {
                return ApprovalDecision.ResetToPending;
            }

            return ApprovalDecision.Allow;
        }
    }
}
