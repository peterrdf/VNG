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

                RetrieveQuery("get-usage-functions-group-by-name.ttl");
                if (string.IsNullOrEmpty(Query))
                {
                    throw new Exception($"SPARQL query is empty.");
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

                return FunctionResult<T>.NotApplicable("No Usage Functions found.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "An error occurred in GetUseFunctions.");
                throw;
            }
        }
    }
}
