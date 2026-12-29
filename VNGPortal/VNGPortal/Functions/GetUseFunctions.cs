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

        public override async Task<object> ExecuteAsync()
        {
            return await ExecuteAsyncCore<UseFunctions>();
        }

        protected override async Task<FunctionResult> ExecuteAsyncCore<T>()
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
                    var useFunctionsRec = new UseFunctions(useFunctions);
                    Variables.Add("useFunctions", useFunctionsRec);
                    Variables.Add("mainUseFunction", new MainUseFunction(useFunctions[0]));

                    Logger.LogInformation("GetUseFunctions completed successfully.");

                    return FunctionResult.Ok(useFunctionsRec, string.Join(", ", useFunctions));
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
