using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public static class FunctionsFactory
    {
        public static JenaFusekiFunction CreateFunction(string functionName, VNGWorkflowBase workflow)
        {
            return functionName switch
            {
                "GET_USE_FUNCTIONS" => new GetUseFunctions(workflow), // #13 — GET_USE_FUNCTIONS {#f13}
                "GET_ZONES" => new GetZones(workflow), // #24 — GET_ZONES {#f24}
                _ => throw new ArgumentException($"Unknown function name: {functionName}")
            };
        }
    }
}
