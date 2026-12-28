namespace VNGPortal.Functions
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
}