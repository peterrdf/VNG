using Lucene.Net.Search;
using VNGPortal.Services;
using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public class GetUseFunctions : SPARQLFunction
    {
        public GetUseFunctions(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override async Task<FunctionResult> ExecuteAsync()
        {
            try
            {
                Logger.LogInformation("GetUseFunctions started.");

                RetrieveQuery("get-use-functions-group-by-name.ttl");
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
                    var useFunctionsVar = new StringListVariable(useFunctions);
                    Variables.Add("useFunctions", useFunctionsVar);
                    Variables.Add("mainUseFunction", new StringVariable(useFunctions[0]));

                    Logger.LogInformation("GetUseFunctions completed successfully.");

                    return FunctionResult.Ok(useFunctionsVar);
                }

                return FunctionResult.NotApplicable("No Use Functions found.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "An error occurred in GetUseFunctions.");
                throw;
            }
        }
    }
}
