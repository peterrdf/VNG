using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public class SPARQLFunction : JenaFusekiFunction
    {
        public SPARQLFunction(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override Task<FunctionResult<T>> RunAsync<T>()
        {
            throw new NotImplementedException("SPARQLFunction.RunAsync() is not implemented. Please implement this method in a derived class.");
        }

        protected IDictionary<string, string> SPARQLs { get => VNGWorkflow.SPARQLs; }

        public string? Query { get; protected set; }
    }
}
