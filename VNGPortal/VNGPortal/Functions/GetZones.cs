using Lucene.Net.Search;
using VNGPortal.Services;
using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public class GetZones : SPARQLFunction
    {
        public GetZones(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override async Task<FunctionResult> ExecuteAsync()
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
                    var zonesVal = new StringListValue(zones);
                    Variables.Add("zones", zonesVal);

                    Logger.LogInformation("GetZones completed successfully.");

                    return FunctionResult.Ok(zonesVal);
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
