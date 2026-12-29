using VNGPortal.Workflows;

namespace VNGPortal.Functions
{
    public class SHACLFunction : JenaFusekiFunction
    {
        public SHACLFunction(VNGWorkflowBase workflow)
            : base(workflow)
        {
        }

        public override Task<FunctionResult<T>> ExecuteAsync<T>()
        {
            throw new NotImplementedException("SHACLFunction.ExecuteAsync() is not implemented. Please implement this method in a derived class.");
        }

        protected string? RetrieveShape(string ttl)
        {
            if (SHACLs.TryGetValue(ttl, out var shaclShapePath))
            {
                Logger.LogInformation("Loading SHACL shape from file: '{SHACLShapePath}'", shaclShapePath);

                SHACLShape? shaclShape = SHACLShapeTurtleDeserializer.Deserialize(shaclShapePath);
                if (shaclShape != null)
                {
                    Shape = ApplyShapeParameters(shaclShape, shaclShape.Shape);
                }

                Logger.LogInformation("SHACL shape loaded: '{Shape}'", Shape);
            }
            else
            {
                throw new Exception($"SHACL shape file not found: '{ttl}'");
            }

            return Shape;
        }

        private string ApplyShapeParameters(SHACLShape shaclShape, string shape)
        {
            return VNGWorkflow.ApplyShapeParameters(shaclShape, shape);
        }

        protected IDictionary<string, string> SHACLs { get => VNGWorkflow.SHACLs; }

        public string? Shape { get; private set; }
    }
}
