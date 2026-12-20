namespace FinCore365.Plugins.Domain
{
    /// <summary>Values match the fc_stage choice column in Dataverse.</summary>
    public enum OnboardingStage
    {
        ApplicationReceived = 100000000,
        InitialReview = 100000001,
        DocumentCollection = 100000002,
        ComplianceAssessment = 100000003,
        RiskAssessment = 100000004,
        Approval = 100000005,
        AccountActivation = 100000006,
        Rejected = 100000007
    }

    public static class OnboardingStageRules
    {
        /// <summary>Returns null when the move is allowed, or a message for the user when it is not.</summary>
        public static string Check(OnboardingStage from, OnboardingStage to, string rejectionReason)
        {
            if (from == to) return null;

            if (from == OnboardingStage.Rejected)
                return "This application was rejected, so its stage can't change.";

            if (from == OnboardingStage.AccountActivation)
                return "This account is already active, so its stage can't change.";

            if (to == OnboardingStage.Rejected)
            {
                if (to == OnboardingStage.Rejected)
{
    if (string.IsNullOrWhiteSpace(rejectionReason)) return "Enter a rejection reason.";
    return null;
}
                return null;
            }

            var step = (int)to - (int)from;
            if (step == 1 || step == -1) return null;

            return "Move the application one stage at a time.";
        }
    }
}
