using System.Text.Json;

namespace VNGPortal.Compliance.Bbl
{
    public record BblRow(
        string Article,
        string? Paragraph,
        string UseFunction,
        string Subject,
        decimal? Number,
        string? Unit,
        string? Text,
        bool NotApplicable,
        DateOnly ValidFrom,
        DateOnly? ValidTo,
        string TableVersion);

    public class JsonBblTableProvider(IConfiguration configuration) : IBblTableProvider
    {
        private readonly Lazy<IReadOnlyList<BblRow>> _rows = new(() => Load(configuration["Bbl:TablePath"]));

        public Task<BblLookup> FindAsync(
            string article, string useFunction, string subject, DateOnly date, CancellationToken cancellationToken)
        {
            var valid = _rows.Value
                .Where(r => r.ValidFrom <= date && (r.ValidTo is null || date <= r.ValidTo))
                .ToList();

            if (!valid.Any(r => string.Equals(r.UseFunction, useFunction, StringComparison.OrdinalIgnoreCase)))
            {
                return Task.FromResult(new BblLookup(BblLookupOutcome.UseFunctionUnknown));
            }

            var row = valid
                .Where(r => r.Article == article
                    && string.Equals(r.UseFunction, useFunction, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(r.Subject, subject, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.ValidFrom)
                .FirstOrDefault();

            if (row is null)
            {
                return Task.FromResult(new BblLookup(BblLookupOutcome.NoEntry));
            }

            if (row.NotApplicable)
            {
                return Task.FromResult(new BblLookup(BblLookupOutcome.NotApplicable));
            }

            var requirement = new BblRequirement(
                new BblValue(row.Number, row.Unit, row.Text),
                new BblArticleReference(row.Article, row.Paragraph, row.TableVersion));

            return Task.FromResult(new BblLookup(BblLookupOutcome.Found, requirement));
        }

        private static IReadOnlyList<BblRow> Load(string? path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                throw new InvalidOperationException("Bbl table path is not configured or the file does not exist.");
            }

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<List<BblRow>>(File.ReadAllText(path), options) ?? [];
        }
    }
}