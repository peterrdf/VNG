using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public abstract class SPARQLFunction : JenaFusekiFunction
    {
        public SPARQLFunction(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        protected string? RetrieveQuery(string ttl)
        {
            if (SPARQLs.TryGetValue(ttl, out var sparqlQueryPath))
            {
                Logger.LogInformation("Loading SPARQL query from file: '{SPARQLQueryPath}'", sparqlQueryPath);

                SPARQLQuery? sparqlQuery = SPARQLQueryTurtleDeserializer.Deserialize(sparqlQueryPath);
                if (sparqlQuery != null)
                {
                    Query = ApplyQueryParameters(sparqlQuery, sparqlQuery.Query);
                }
                
                Logger.LogInformation("SPARQL query loaded: '{Query}'", Query);
            }
            else
            {
                throw new Exception($"SPARQL query file not found: '{ttl}'");
            }

            return Query;
        }

        private string ApplyQueryParameters(SPARQLQuery sparqlQuery, string query)
        {
            return VNGWorkflow.ApplyQueryParameters(sparqlQuery, query);
        }

        protected IDictionary<string, string> SPARQLs { get => VNGWorkflow.SPARQLs; }

        public string? Query { get; protected set; }
    }
}
