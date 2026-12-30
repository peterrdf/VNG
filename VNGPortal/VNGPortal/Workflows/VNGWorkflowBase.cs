using System.Text;
using System.Text.RegularExpressions;
using VNGPortal.Services;

namespace VNGPortal.Workflows
{
    public abstract class VNGWorkflowBase
    {
        #region Fields
        private readonly Workflow _workflow;
        private readonly Dictionary<string, Value> _variables = new();
        private readonly IConfiguration _configuration;
        private readonly ILogger _logger;        
        private readonly ISignalRStatusService _signalRStatusService;
        private readonly string _signalRGroupName;        
        #endregion // Fields

        #region Methods
        public VNGWorkflowBase(IConfiguration configuration, ILogger logger, ISignalRStatusService signalRStatusService, string signalRGroupName, Workflow workflow)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _signalRStatusService = signalRStatusService ?? throw new ArgumentNullException(nameof(signalRStatusService));
            _signalRGroupName = signalRGroupName ?? throw new ArgumentNullException(nameof(signalRGroupName));
            _workflow = workflow ?? throw new ArgumentNullException(nameof(workflow));
        }

        public abstract Task<bool> ExecuteAsync(TaskDescriptor taskDescriptor);

        protected async Task<Tuple<string, string, int>> ExecuteProcess(
            string exePath, 
            string args,
            string workingDirectory = "", 
            int timeoutHours = 1, 
            IEnumerable<string>? extraPathEntries = null)
        {
            var process = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = args,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = workingDirectory,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                }
            };

            // IIS worker processes do not inherit the interactive user PATH - inject any extra path entries if provided
            if (extraPathEntries != null)
            {
                var currentPath = process.StartInfo.EnvironmentVariables["PATH"] ?? string.Empty;
                var injected = string.Join(Path.PathSeparator.ToString(), extraPathEntries);
                process.StartInfo.EnvironmentVariables["PATH"] = $"{injected}{Path.PathSeparator}{currentPath}";
            }

            var outputBuilder = new StringBuilder();
            var outputLock = new object();
            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                {
                    _logger.LogInformation(e.Data);
                    lock (outputLock)
                    {
                        outputBuilder.AppendLine(e.Data);
                    }
                }
            };

            var errorBuilder = new StringBuilder();
            var errorLock = new object();
            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                {
                    _logger.LogError(e.Data);
                    lock (errorLock)
                    {
                        errorBuilder.AppendLine(e.Data);
                    }
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            int timeoutMilliseconds = timeoutHours * 60 * 60 * 1000;
            var timeoutTask = Task.Delay(timeoutMilliseconds);
            var processTask = process.WaitForExitAsync();

            var completedTask = await Task.WhenAny(processTask, timeoutTask);

            if (completedTask == timeoutTask)
            {
                _logger.LogError($"Process timed out after {timeoutHours} hours. Killing process...");
                process.Kill(entireProcessTree: true);
                return Tuple.Create(outputBuilder.ToString(), errorBuilder.ToString(), -1);
            }

            return Tuple.Create(outputBuilder.ToString(), errorBuilder.ToString(), process.ExitCode);
        }

        public static string ToDatasetName(string value) =>
            Regex.Replace(value, @"[^A-Za-z0-9_\-]", "_");

        public string ApplyQueryParameters(SPARQLQuery sparqlQuery, string query)
        {
            foreach (var param in sparqlQuery.ParameterList.Where(p => p.Type == "template" && !string.IsNullOrEmpty(p.RegExpr)))
            {
                string? value = param.Value;
                if (string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(param.Name) &&
                    Variables.TryGetValue(param.Name, out var variable))
                {
                    value = variable.ToString();
                }

                if (string.IsNullOrEmpty(value))
                {
                    throw new Exception($"SPARQL query '{sparqlQuery.Id}': no value for template parameter '{param.Name}' ({param.Target}).");
                }

                // The value is placed inside a SPARQL string literal
                var escapedValue = value.Replace("\\", "\\\\").Replace("\"", "\\\"");

                query = Regex.Replace(query, param.RegExpr, m =>
                {
                    if (!string.IsNullOrEmpty(param.RegExprGroup) && m.Groups[param.RegExprGroup].Success)
                    {
                        var group = m.Groups[param.RegExprGroup];
                        return m.Value.Substring(0, group.Index - m.Index) + escapedValue + m.Value.Substring(group.Index - m.Index + group.Length);
                    }
                    return escapedValue;
                });

                Logger.LogInformation("SPARQL query '{QueryId}' - Template Argument: '{Target}' = '{Value}'", sparqlQuery.Id, param.Target, value);
            }

            return query;
        }

        public string ApplyShapeParameters(SHACLShape shaclShape, string shape)
        {
            foreach (var param in shaclShape.ParameterList.Where(p => p.Type == "template" && !string.IsNullOrEmpty(p.RegExpr)))
            {
                string? value = param.Value;
                if (string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(param.Name) &&
                    Variables.TryGetValue(param.Name, out var variable))
                {
                    value = variable.ToString();
                }

                if (string.IsNullOrEmpty(value))
                {
                    throw new Exception($"SHACL shape '{shaclShape.Id}': no value for template parameter '{param.Name}' ({param.Target}).");
                }

                // Keep quotes and backslashes from terminating a SPARQL string literal
                var escapedValue = value.Replace("\\", "\\\\").Replace("\"", "\\\"");

                shape = Regex.Replace(shape, param.RegExpr, m =>
                {
                    if (!string.IsNullOrEmpty(param.RegExprGroup) && m.Groups[param.RegExprGroup].Success)
                    {
                        var group = m.Groups[param.RegExprGroup];
                        return m.Value.Substring(0, group.Index - m.Index) + escapedValue + m.Value.Substring(group.Index - m.Index + group.Length);
                    }
                    return escapedValue;
                });

                Logger.LogInformation("SHACL shape '{ShapeId}' - Template Argument: '{Target}' = '{Value}'", shaclShape.Id, param.Target, value);
            }

            return shape;
        }
        #endregion // Methods

        #region Properties
        public IConfiguration Configuration => _configuration;
        public ILogger Logger => _logger;
        protected ISignalRStatusService SignalRStatusService => _signalRStatusService;
        public abstract string Name { get; }
        public abstract string Description { get; }
        public string DatasetName { get; set; } = string.Empty;
        public Workflow Workflow => _workflow;
        public IDictionary<string, string> SPARQLs { get; set; } = new Dictionary<string, string>();
        public IDictionary<string, string> SHACLs { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, Value> Variables => _variables;
        public abstract SPARQL.Server? SPARQLServer { get; protected set; }        
        #endregion // Properties
    }
}
