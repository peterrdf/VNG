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

        public override async Task<FunctionResult<T>> ExecuteAsync<T>()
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
                    Variables.Add("zones", new Zones(zones));

                    Logger.LogInformation("GetZones completed successfully.");

                    return (FunctionResult<T>)(object)FunctionResult<Zones>.Ok(new Zones(zones));
                }

                return FunctionResult<T>.NotApplicable("No Zones found.");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "An error occurred in GetZones.");
                throw;
            }
        }
    }
}
