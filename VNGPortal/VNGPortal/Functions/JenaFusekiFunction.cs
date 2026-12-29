using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public abstract class JenaFusekiFunction : FunctionBase
    {
        public JenaFusekiFunction(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        protected string DatasetName { get => VNGWorkflow.DatasetName; }
        protected SPARQL.Server? SPARQLServer { get => VNGWorkflow.SPARQLServer; }
    }
}
