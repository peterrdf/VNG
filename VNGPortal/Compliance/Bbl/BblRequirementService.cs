using VNGPortal.Compliance;

namespace VNGPortal.Compliance.Bbl
{
    public class BblRequirementService(IBblTableProvider provider) : IBblRequirementService
    {
        public async Task<FunctionResult<BblRequirement>> GetBblRequirementAsync(
            string article, string? useFunction, string subject, DateOnly date,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(useFunction))
            {
                return FunctionResult<BblRequirement>.Insufficient("Use function unknown");
            }

            var lookup = await provider.FindAsync(article, useFunction, subject, date, cancellationToken);

            return lookup.Outcome switch
            {
                BblLookupOutcome.Found => FunctionResult<BblRequirement>.Ok(lookup.Requirement!),
                BblLookupOutcome.NotApplicable => FunctionResult<BblRequirement>.NotApplicable($"Bbl {article}: not applicable"),
                BblLookupOutcome.UseFunctionUnknown => FunctionResult<BblRequirement>.Insufficient("Use function unknown"),
                _ => FunctionResult<BblRequirement>.Insufficient($"No Bbl entry for {article} / {useFunction} / {subject} on {date:yyyy-MM-dd}")
            };
        }
    }
}