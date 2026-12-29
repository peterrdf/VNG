using VNGPortal.Services;
using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public abstract class FunctionBase
    {
        public FunctionBase(VNGWorkflowBase vngWorkflow)
        {
            VNGWorkflow = vngWorkflow ?? throw new ArgumentNullException(nameof(vngWorkflow));
        }

        public abstract Task<object> ExecuteAsync();

        protected abstract Task<FunctionResult> ExecuteAsyncCore<T>();

        protected VNGWorkflowBase VNGWorkflow { get; }        
        protected IDictionary<string, object> Variables { get => VNGWorkflow.Variables; }
        protected IConfiguration Configuration { get => VNGWorkflow.Configuration; }
        protected ILogger Logger { get => VNGWorkflow.Logger; }        
    }
}
