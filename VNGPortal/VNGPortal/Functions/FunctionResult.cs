namespace VNGPortal.Functions
{
    public enum FunctionStatus
    {
        Ok,
        ReviewRequired,
        NotApplicable,
        InsufficientData
    }

    public record FunctionResult(FunctionStatus Status, object? Value, string? StringValue, string? Reason = null)
    {
        public static FunctionResult Ok(object value, string? stringValue) => new(FunctionStatus.Ok, value, stringValue);

        public static FunctionResult Review(object? value, string reason) => new(FunctionStatus.ReviewRequired, value, default, reason);

        public static FunctionResult NotApplicable(string? reason = null) => new(FunctionStatus.NotApplicable, default, default, reason);

        public static FunctionResult Insufficient(string reason) => new(FunctionStatus.InsufficientData, default, default, reason);
    }
}