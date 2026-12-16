using VNGPortal.Compliance;

namespace VNGPortal.Compliance.Bbl
{
    public record BblArticleReference(string Article, string? Paragraph, string TableVersion);

    public record BblValue(decimal? Number, string? Unit, string? Text);

    public record BblRequirement(BblValue Value, BblArticleReference Reference);

    public enum BblLookupOutcome
    {
        Found,
        NotApplicable,
        UseFunctionUnknown,
        NoEntry
    }

    public record BblLookup(BblLookupOutcome Outcome, BblRequirement? Requirement = null);

    public interface IBblTableProvider
    {
        Task<BblLookup> FindAsync(
            string article, string useFunction, string subject, DateOnly date, CancellationToken cancellationToken);
    }

    public interface IBblRequirementService
    {
        Task<FunctionResult<BblRequirement>> GetBblRequirementAsync(
            string article, string? useFunction, string subject, DateOnly date,
            CancellationToken cancellationToken = default);
    }
}