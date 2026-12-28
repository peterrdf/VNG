using Lucene.Net.Search;
using VNGPortal.Services;
using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public record UseFunctions(IList<string> Functions);
    public record MainUseFunction(string Function);

    public class GetUseFunctions : SPARQLFunction
    {
        public GetUseFunctions(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override async Task<FunctionResult<T>> RunAsync<T>()
        {
            try
            {
                Logger.LogInformation("GetUseFunctions started.");

                if (SPARQLs.TryGetValue("get-use-functions-group-by-name.ttl", out var sparqlQueryPath))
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
                    throw new Exception("SPARQL query file not found: 'get-use-functions-group-by-name.ttl'");
                }

                if (SPARQLServer == null)
                {
                    throw new Exception("SPARQLServer is not initialized.");
                }

                var queryResult = await SPARQLServer.ExecuteQueryAsync(DatasetName, Query);
                var useFunctions = await SPARQLServer.RetrieveValues(queryResult, "function");
                if ((useFunctions != null) && (useFunctions.Count > 0))
                {
                    Variables.Add("useFunctions", new UseFunctions(useFunctions));
                    Variables.Add("mainUseFunction", new MainUseFunction(useFunctions[0]));

                    Logger.LogInformation("GetUseFunctions completed successfully.");

                    return (FunctionResult<T>)(object)FunctionResult<UseFunctions>.Ok(new UseFunctions(useFunctions));
                }

                return FunctionResult<T>.NotApplicable("No Use Functions found.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "An error occurred in GetUseFunctions.");
                throw;
            }
        }
    }
}
