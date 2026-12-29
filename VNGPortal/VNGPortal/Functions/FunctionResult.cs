using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public enum FunctionStatus
    {
        Ok,
        ReviewRequired,
        NotApplicable,
        InsufficientData
    }

    public record FunctionResult(FunctionStatus Status, Variable? Value, string? Reason = null)
    {
        public static FunctionResult Ok(Variable value) => new(FunctionStatus.Ok, value);

        public static FunctionResult Review(Variable? value, string reason) => new(FunctionStatus.ReviewRequired, value, reason);

        public static FunctionResult NotApplicable(string? reason = null) => new(FunctionStatus.NotApplicable, default, reason);

        public static FunctionResult Insufficient(string reason) => new(FunctionStatus.InsufficientData, default, reason);
    }
}