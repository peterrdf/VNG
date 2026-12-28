using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public class SHACLFunction : JenaFusekiFunction
    {
        public SHACLFunction(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override Task<FunctionResult<T>> RunAsync<T>()
        {
            throw new NotImplementedException("SHACLFunction.RunAsync() is not implemented. Please implement this method in a derived class.");
        }

        protected IDictionary<string, string> SHACLs { get => VNGWorkflow.SHACLs; }

        public string? Shape { get; }
    }
}
