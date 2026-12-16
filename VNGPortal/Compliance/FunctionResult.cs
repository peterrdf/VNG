namespace VNGPortal.Compliance
{
    public enum FunctionStatus
    {
        Ok,
        ReviewRequired,
        NotApplicable,
        InsufficientData
    }

    public record FunctionResult<T>(FunctionStatus Status, T? Value, string? Reason = null)
    {
        public static FunctionResult<T> Ok(T value) => new(FunctionStatus.Ok, value);

        public static FunctionResult<T> Review(T? value, string reason) => new(FunctionStatus.ReviewRequired, value, reason);

        public static FunctionResult<T> NotApplicable(string? reason = null) => new(FunctionStatus.NotApplicable, default, reason);

        public static FunctionResult<T> Insufficient(string reason) => new(FunctionStatus.InsufficientData, default, reason);
    }

    public enum CheckStatus
    {
        Compliant,
        NonCompliant,
        ReviewRequired,
        NotApplicable,
        InsufficientData
    }

    public record RuleCheckResult(
        string RuleId,
        CheckStatus Status,
        IReadOnlyList<object> Results,
        IReadOnlyList<string> ReviewReasons,
        IReadOnlyList<string> Warnings)
    {
        // Pattern used by every procedure: NON_COMPLIANT > REVIEW_REQUIRED > COMPLIANT.
        public static RuleCheckResult Create(
            string ruleId,
            IReadOnlyList<(bool NonCompliant, object Evidence)> results,
            IReadOnlyList<string> reviewReasons,
            IReadOnlyList<string> warnings)
        {
            var status = results.Any(r => r.NonCompliant)
                ? CheckStatus.NonCompliant
                : reviewReasons.Count > 0
                    ? CheckStatus.ReviewRequired
                    : CheckStatus.Compliant;

            return new RuleCheckResult(ruleId, status, results.Select(r => r.Evidence).ToList(), reviewReasons, warnings);
        }
    }
}