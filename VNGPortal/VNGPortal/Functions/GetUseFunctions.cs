using Lucene.Net.Search;
using VNGPortal.Services;
using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public record UsageFunctions(IList<string> Functions);
    public record MainUsageFunction(string Function);

    public class GetUsageFunctions : SPARQLFunction
    {
        public GetUsageFunctions(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override async Task<FunctionResult<T>> RunAsync<T>()
        {
            try
            {
                Logger.LogInformation("GetUsageFunctions started.");

                if (SPARQLs.TryGetValue("get-usage-functions-group-by-name.ttl", out var sparqlQueryPath))
                {
                    Logger.LogInformation("Loading SPARQL query from file: '{SPARQLQueryPath}'", sparqlQueryPath);
                    SPARQLQuery? sparqlQuery = SPARQLQueryTurtleDeserializer.Deserialize(sparqlQueryPath);
                    Query = sparqlQuery?.Query ?? string.Empty;
                    if (string.IsNullOrEmpty(Query))
                    {
                        throw new Exception($"SPARQL query is empty.");
                    }
                    Logger.LogInformation("SPARQL query loaded: '{Query}'", Query);
                }
                else
                {
                    throw new Exception("SPARQL query file not found: 'get-usage-functions-group-by-name.ttl'");
                }

                if (SPARQLServer == null)
                {
                    throw new Exception("SPARQLServer is not initialized.");
                }

                var queryResult = await SPARQLServer.ExecuteQueryAsync(DatasetName, Query);
                var usageFunctions = await SPARQLServer.RetrieveValues(queryResult, "function");
                if ((usageFunctions != null) && (usageFunctions.Count > 0))
                {
                    Variables.Add("usageFunctions", new UsageFunctions(usageFunctions));
                    Variables.Add("mainUsageFunction", new MainUsageFunction(usageFunctions[0]));

                    Logger.LogInformation("GetUsageFunctions completed successfully.");

                    return (FunctionResult<T>)(object)FunctionResult<UsageFunctions>.Ok(new UsageFunctions(usageFunctions));
                }

                return FunctionResult<T>.NotApplicable("No Usage Functions found.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "An error occurred in GetUsageFunctions.");
                throw;
            }
        }
    }
}
