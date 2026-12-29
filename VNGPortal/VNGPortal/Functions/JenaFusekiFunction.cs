using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public class JenaFusekiFunction : FunctionBase
    {
        public JenaFusekiFunction(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override Task<FunctionResult<T>> ExecuteAsync<T>()
        {
            throw new NotImplementedException("JenaFusekiFunction.ExecuteAsync() is not implemented. Please implement this method in a derived class.");
        }

        protected string DatasetName { get => VNGWorkflow.DatasetName; }
        protected SPARQL.Server? SPARQLServer { get => VNGWorkflow.SPARQLServer; }
    }
}
