using Lucene.Net.Search;
using VNGPortal.Services;
using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public record Zones(IList<string> Values);

    public class GetZones : SPARQLFunction
    {
        public GetZones(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override async Task<object> ExecuteAsync()
        {
            return await ExecuteAsyncCore<Zones>();
        }

        protected override async Task<FunctionResult> ExecuteAsyncCore<T>()
        {
            try
            {
                Logger.LogInformation("GetZones started.");

                RetrieveQuery("get-zones-group-by-name.ttl");
                if (string.IsNullOrEmpty(Query))
                {
                    throw new Exception($"SPARQL query is empty.");
                }

                if (SPARQLServer == null)
                {
                    throw new Exception("SPARQLServer is not initialized.");
                }

                var queryResult = await SPARQLServer.ExecuteQueryAsync(DatasetName, Query);
                var zones = await SPARQLServer.RetrieveValues(queryResult, "function");
                if ((zones != null) && (zones.Count > 0))
                {
                    var zonesRec = new Zones(zones);
                    Variables.Add("zones", zonesRec);

                    Logger.LogInformation("GetZones completed successfully.");

                    return (FunctionResult)(object)FunctionResult.Ok(zonesRec, string.Join(", ", zones));
                }

                return FunctionResult.NotApplicable("No Zones found.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "An error occurred in GetZones.");
                throw;
            }
        }
    }
}
