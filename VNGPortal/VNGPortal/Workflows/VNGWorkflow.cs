using AngleSharp.Dom;
using Lucene.Net.Search;
using Microsoft.Extensions.Logging;
using RDF;
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using VDS.RDF.Query;
using VNGPortal.Compliance.Bbl;
using VNGPortal.IFC2RDF;
using VNGPortal.Pages;
using VNGPortal.Services;
using static System.Net.Mime.MediaTypeNames;

namespace VNGPortal.Workflows
{
    public class VNGWorkflow : WorkflowBase
    {
        #region Methods
        public VNGWorkflow(IConfiguration configuration, ILogger logger, ISignalRStatusService signalRStatusService, string signalRGroupName, Workflow workflow)
            : base(configuration, logger, signalRStatusService, signalRGroupName, workflow)
        {
        }

        public override async Task<bool> ExecuteAsync(TaskDescriptor taskDescriptor)
        {
            TaskDescriptor = taskDescriptor;

            await SignalRStatusService.SendProgressUpdate(taskDescriptor.SignalRGroupName, 0, $"Workflow for model '{taskDescriptor.Model}' started...", false);

            var currentStep = 0;
            var stepsCount = Workflow.Steps.Count;

            var isLinuxPlatform = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
            var fileStorage = isLinuxPlatform ? "FileStorageLinux" : "FileStorage";

            var modelsDir = Configuration[$"{fileStorage}:ModelsDir"]!;
            var idsDir = Configuration[$"{fileStorage}:IDSDir"]!;
            var sparqlDir = Configuration[$"{fileStorage}:SPARQLDir"]!;
            var shaclDir = Configuration[$"{fileStorage}:SHACLDir"]!;

            ModelDir = Path.Combine(modelsDir, taskDescriptor.TaskId);
            var modelPath = Path.Combine(ModelDir, taskDescriptor.Model);

            SPARQLServer = new SPARQL.Server(Logger);
            DatasetName = ToDatasetName(taskDescriptor.Model + "-" + taskDescriptor.WorkflowId + "-" + taskDescriptor.TaskId);
            //DatasetName = "test1"; // Debugging: use a fixed dataset name for testing

            //
            // Execute workflow steps
            //

            WorkflowStorage workflowStorage = new WorkflowStorage(Configuration, Logger);
            SPARQLQueries = workflowStorage.LoadSPARQLs();
            var shaclShapes = workflowStorage.LoadSHACLs();

            for (int i = 0; Workflow.Steps != null && i < Workflow.Steps.Count; i++)
            {
                var step = Workflow.Steps[i];
                currentStep++;

                string message = $"(Step {currentStep}/{stepsCount}) Executing workflow step: '{step.Name}'...";
                if (!string.IsNullOrEmpty(step.Description))
                {
                    message += $"<br />ℹ {step.Description}";
                }
                await SignalRStatusService.SendProgressUpdate(
                    taskDescriptor.SignalRGroupName,
                    (float)currentStep / stepsCount,
                    message,
                    false);

                try
                {
                    switch (step.Type)
                    {
                        case "CHECK-GEOREFERENCING":
                            {
                                if (await IsGeoReferenced(modelPath))
                                {
                                    Logger.LogInformation("Workflow step: '{StepName}' executed successfully. Geo-referencing found.", step.Name);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully. Geo-referencing found.",
                                        false);
                                }
                                else
                                {
                                    Logger.LogWarning("Workflow step: '{StepName}' executed successfully. No Geo-referencing found.", step.Name);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully. No Geo-referencing found.",
                                        false);
                                }
                            }
                            break;

                        case "IFC2RDF":
                            {
                                var jarPath = Path.Combine(Directory.GetCurrentDirectory(), "IFC2RDF", "ifc2rdf-1.4.7-shaded.jar");
                                var javaPath = Configuration[$"{(isLinuxPlatform ? "ToolsLinux" : "Tools")}:JavaPath"]!;
                                var jvmArgs = isLinuxPlatform
                                    ? "-Xms8g -Xmx8g "
                                    : string.Empty;
                                var (output, error, exitCode) = await ExecuteProcess(
                                    exePath: javaPath,
                                    args: $"{jvmArgs}-jar \"{jarPath}\" --baseURI http://vng.nl/geometry/ --dir \"{ModelDir}\""
                                );
                                if (exitCode == 0)
                                {
                                    Logger.LogInformation("Workflow step: '{StepName}' executed successfully.", step.Name);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully.",
                                        false);
                                }
                                else
                                {
                                    throw new Exception($"Workflow step: '{step.Name}' failed for model {taskDescriptor.TaskId} with exit code {exitCode}");
                                }
                            }
                            break;

                        case "IFCGEOMETRY2RDF":
                            {
                                var geometry2RDF = new Geometry2RDF(Logger);
                                await geometry2RDF.Run(modelPath);

                                Logger.LogInformation("Workflow step: '{StepName}' executed successfully.", step.Name);
                                await SignalRStatusService.SendProgressUpdate(
                                    taskDescriptor.SignalRGroupName,
                                    (float)currentStep / stepsCount,
                                    $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully.",
                                    false);
                            }
                            break;

                        case "CREATE-SPARQL-DATASET":
                            {
                                // Add data to the Jena-Fuseki database
                                SPARQLServer.CreateDataset(DatasetName);
                                if (SPARQLServer.AddData(DatasetName, new List<string>
                                    {
                                        Path.Combine(ModelDir, Path.GetFileNameWithoutExtension(modelPath) + ".ttl"),
                                        Path.Combine(ModelDir, Path.GetFileNameWithoutExtension(modelPath) + "_geometry.trig")
                                    }))
                                {
                                    Logger.LogInformation("Workflow step: '{StepName}' executed successfully.", step.Name);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully.",
                                        false);
                                }
                                else
                                {
                                    throw new Exception($"Workflow step: '{step.Name}' failed for model {taskDescriptor.TaskId}");
                                }
                            }
                            break;

                        case "SPARQL":
                            {
                                string query = string.Empty;
                                if (step.Parameters.ContainsKey("query"))
                                {
                                    query = step.Parameters["query"];
                                }

                                if (string.IsNullOrEmpty(query))
                                {
                                    if (step.Parameters.ContainsKey("queryUri"))
                                    {
                                        string queryUri = step.Parameters["queryUri"];
                                        if (!string.IsNullOrEmpty(queryUri) && SPARQLQueries.TryGetValue(queryUri, out var sparqlQueryPath))
                                        {
                                            Logger.LogInformation("Loading SPARQL query from file: '{SPARQLQueryPath}'", sparqlQueryPath);
                                            SPARQLQuery? sparqlQuery = SPARQLQueryTurtleDeserializer.Deserialize(sparqlQueryPath);
                                            query = sparqlQuery?.Query ?? string.Empty;
                                            Logger.LogInformation("SPARQL query loaded: '{Query}'", query);
                                        }
                                    }
                                }

                                if (string.IsNullOrEmpty(query))
                                {
                                    throw new Exception($"SPARQL query is empty for workflow step: '{step.Name}'");
                                }

                                await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, "SPARQL Query", query, "", false);
                                if (await SPARQLServer.ExecuteInsertAsync(DatasetName, query))
                                {
                                    Logger.LogInformation("Workflow step {StepName} executed successfully.", step.Name);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully.",
                                        false);
                                }
                                else
                                {
                                    throw new Exception($"Workflow step: '{step.Name}' failed for model {taskDescriptor.TaskId}");
                                }
                            }
                            break;

                        case "3DVIEW":
                            {
                                if (!step.Parameters.ContainsKey("queries"))
                                {
                                    throw new Exception($"3DVIEW workflow step: '{step.Name}' is missing 'queries' parameter.");
                                }

                                var geometryQueries = step.Parameters.GetGeometryQueries();
                                if (geometryQueries == null || geometryQueries.Count == 0)
                                {
                                    throw new Exception($"3DVIEW workflow step: '{step.Name}' has no valid geometry queries.");
                                }

                                long owlModel = Engine.CreateModel();
                                Engine.SetOverrideFileIO(owlModel, Engine.flagbit0 + Engine.flagbit4, Engine.flagbit0 + Engine.flagbit4);
                                try
                                {
                                    foreach (var geometryQuery in geometryQueries)
                                    {
                                        await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, "SPARQL Query", geometryQuery.Query, "", false);

                                        var queryResult = await SPARQLServer.ExecuteQueryAsync(DatasetName, geometryQuery.Query);
                                        await SPARQLServer.RetrieveGeometry(queryResult, geometryQuery.GeometryVariable, owlModel);
                                    }

                                    var viewModel = $"3dview_{Guid.NewGuid().ToString()}.bin";
                                    var viewModelPath = Path.Combine(ModelDir, viewModel);
                                    Engine.SaveModel(owlModel, viewModelPath);

                                    await SignalRStatusService.Send3DViewUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        new _3DViewUpdate
                                        {
                                            Title = "3D View",
                                            WorkflowId = taskDescriptor.TaskId,
                                            Model = viewModel,
                                            Error = false
                                        });
                                }
                                catch (Exception ex)
                                {
                                    Logger.LogError(ex, "Error executing 3DVIEW workflow step: '{StepName}'", step.Name);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        0,
                                        $"Error executing 3DVIEW workflow step: '{step.Name}'.",
                                        true);
                                    throw;
                                }
                            }
                            break;

                        case "TEXTVIEW":
                            {
                                if (!step.Parameters.ContainsKey("queries"))
                                {
                                    throw new Exception($"TEXTVIEW workflow step: '{step.Name}' is missing 'queries' parameter.");
                                }

                                var variableQueries = step.Parameters.GetVariableQueries();
                                if (variableQueries == null || variableQueries.Count == 0)
                                {
                                    throw new Exception($"TEXTVIEW workflow step: '{step.Name}' has no valid geometry queries.");
                                }

                                long owlModel = Engine.CreateModel();
                                try
                                {
                                    foreach (var variableQuery in variableQueries)
                                    {
                                        await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, "SPARQL Query", variableQuery.Query, "", false);

                                        var queryResult = await SPARQLServer.ExecuteQueryAsync(DatasetName, variableQuery.Query);
                                        var text = variableQuery.ValueVariableLabel + ": ";
                                        text += await SPARQLServer.RetrieveValue(queryResult, variableQuery.ValueVariable, owlModel);
                                        text += "\n";

                                        await SignalRStatusService.SendProgressUpdate(
                                            taskDescriptor.SignalRGroupName,
                                            (float)currentStep / stepsCount,
                                            text,
                                            false);
                                    }

                                    Logger.LogInformation("Workflow step {StepName} executed successfully.", step.Name);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully.",
                                        false);
                                }
                                catch (Exception ex)
                                {
                                    Logger.LogError(ex, "Error executing TEXTVIEW workflow step: '{StepName}'", step.Name);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        0,
                                        $"Error executing TEXTVIEW workflow step: '{step.Name}'.",
                                        true);
                                    throw;
                                }
                            }
                            break;

                        case "SHACL":
                            {
                                string shape = string.Empty;
                                if (step.Parameters.ContainsKey("shape"))
                                {
                                    shape = step.Parameters["shape"];
                                }

                                SHACLValidation? shaclValidation = null;
                                if (step.Parameters.ContainsKey("shaclValidationRef"))
                                {
                                    var shaclValidationRef = step.Parameters["shaclValidationRef"];
                                    if (!string.IsNullOrEmpty(shaclValidationRef) && shaclShapes.TryGetValue(shaclValidationRef, out var shaclValidationPath))
                                    {
                                        Logger.LogInformation("Loading SHACL validation from file: '{SHACLValidationPath}'", shaclValidationPath);

                                        shaclValidation = SHACLValidationTurtleDeserializer.Deserialize(shaclValidationPath);
                                        if (shaclValidation != null)
                                        {
                                            if (!string.IsNullOrEmpty(shaclValidation.ShapeUri))
                                            {
                                                Logger.LogInformation("Loading SHACL shape from file: '{SHACLShapePath}'", Path.Combine(shaclDir, shaclValidation.ShapeUri));

                                                // #todo: use http source instead of local file
                                                var shapeFilePath = Path.Combine(shaclDir, shaclValidation.ShapeUri);
                                                Logger.LogInformation("Loading SHACL shape from file: '{ShapeFilePath}'", shapeFilePath);

                                                var shachlShape = SHACLShapeTurtleDeserializer.Deserialize(shapeFilePath);
                                                shape = shachlShape?.Shape ?? string.Empty;
                                                if (shachlShape != null)
                                                {
                                                    shape = ApplyShapeParameters(shachlShape, shape);
                                                }
                                                Logger.LogInformation("SHACL shape loaded: '{Shape}'", shape);
                                            }
                                            else
                                            {
                                                shape = shaclValidation.Shape;
                                            }
                                        }
                                    }
                                }

                                if (string.IsNullOrEmpty(shape))
                                {
                                    throw new Exception($"SHACL shape is empty for workflow step: '{step.Name}'");
                                }

                                var shaclGraph = step.Parameters.TryGetValue("shaclGraph", out var graphParameter) && !string.IsNullOrEmpty(graphParameter)
                                    ? graphParameter
                                    : "https://vng.nl/geometries/";
                                Logger.LogInformation("Executing SHACL validation for shape: '{Shape}' in graph: '{Graph}'", shape, shaclGraph);

                                var result = await SPARQLServer.ExecuteSHACLAsync(DatasetName, shaclGraph, shape);
                                if (!string.IsNullOrEmpty(result))
                                {
                                    bool hasViolations = result.IndexOf("sh:Violation") != -1;
                                    await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, $"{step.Name} - SHACL Validation Report", "", result, hasViolations);
                                    await CreateSHACLViews(
                                        shaclValidation,
                                        result);
                                }

                                Logger.LogInformation("Workflow step: {StepName} executed successfully.", step.Name);
                                await SignalRStatusService.SendProgressUpdate(
                                    taskDescriptor.SignalRGroupName,
                                    (float)currentStep / stepsCount,
                                    $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully.",
                                    false);
                            }
                            break;

                        case "IDS":
                            {
                                string idsFile = step.Parameters["idsFile"];
                                var idsPath = Path.Combine(idsDir, idsFile);
                                var idsFileContent = await File.ReadAllTextAsync(idsPath);
                                await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, $"IDS File: '{idsFile}'", FormatXML(idsFileContent), "", false);

                                var (output, error, exitCode) = await ExecuteProcess(
                                    exePath: isLinuxPlatform ? "./IDSValidator" : "./IDSValidator.exe",
                                    args: $"\"{modelPath}\" \"{idsPath}\""
                                );
                                if (exitCode == 0)
                                {
                                    Logger.LogInformation("Workflow step: '{StepName}' executed successfully.", step.Name);
                                    await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, $"{step.Name} - IDS Validation Report", "", output, output.IndexOf("ERROR") != -1);
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully.",
                                        false);
                                }
                                else
                                {
                                    await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, $"{step.Name} - IDS Validation Report", "", output, true);
                                }
                            }
                            break;

                        // #13 — GET_USE_FUNCTIONS {#f13}
                        case "GET_USE_FUNCTIONS":
                            {
                                var query = string.Empty;
                                if (SPARQLQueries.TryGetValue("get-use-functions-group-by-name.ttl", out var sparqlQueryPath))
                                {
                                    Logger.LogInformation("Loading SPARQL query from file: '{SPARQLQueryPath}'", sparqlQueryPath);
                                    SPARQLQuery? sparqlQuery = SPARQLQueryTurtleDeserializer.Deserialize(sparqlQueryPath);
                                    query = sparqlQuery?.Query ?? string.Empty;
                                    if (string.IsNullOrEmpty(query))
                                    {
                                        throw new Exception($"SPARQL query is empty for workflow step: '{step.Name}'");
                                    }
                                    Logger.LogInformation("SPARQL query loaded: '{Query}'", query);
                                }

                                await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, "SPARQL Query", query, "", false);
                                var queryResult = await SPARQLServer.ExecuteQueryAsync(DatasetName, query);
                                var useFunctions = await SPARQLServer.RetrieveValues(queryResult, "function");
                                if ((useFunctions != null) && (useFunctions.Count > 0))
                                {
                                    Variables.Add("useFunctions", useFunctions);
                                    Variables.Add("mainUseFunction", useFunctions[0]);

                                    Logger.LogInformation("Workflow step: '{StepName}' executed successfully. Use Functions: '{UseFunctions}'", step.Name, string.Join(", ", useFunctions));
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully. Use Functions: '{string.Join(", ", useFunctions)}'.",
                                        false);
                                }
                                else
                                {
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully. No Use Functions found.",
                                        false);
                                }
                            }
                            break;

                        // #24 — GET_ZONES {#f24}
                        case "GET_ZONES":
                            {
                                // #todo: implement GET_ZONES workflow step and parameter
                                var query = string.Empty;
                                if (SPARQLQueries.TryGetValue("get-zones-group-by-name.ttl", out var sparqlQueryPath))
                                {
                                    Logger.LogInformation("Loading SPARQL query from file: '{SPARQLQueryPath}'", sparqlQueryPath);
                                    SPARQLQuery? sparqlQuery = SPARQLQueryTurtleDeserializer.Deserialize(sparqlQueryPath);
                                    query = sparqlQuery?.Query ?? string.Empty;
                                    if (string.IsNullOrEmpty(query))
                                    {
                                        throw new Exception($"SPARQL query is empty for workflow step: '{step.Name}'");
                                    }
                                    Logger.LogInformation("SPARQL query loaded: '{Query}'", query);
                                }
                                await SignalRStatusService.SendQueryUpdate(taskDescriptor.SignalRGroupName, "SPARQL Query", query, "", false);
                                var queryResult = await SPARQLServer.ExecuteQueryAsync(DatasetName, query);
                                var zones = await SPARQLServer.RetrieveValues(queryResult, "zone");
                                if ((zones != null) && (zones.Count > 0))
                                {
                                    Variables.Add("zones", zones);
                                    Logger.LogInformation("Workflow step: '{StepName}' executed successfully. Zones: '{Zones}'", step.Name, string.Join(", ", zones));
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully. Zones: '{string.Join(", ", zones)}'.",
                                        false);
                                }
                                else
                                {
                                    await SignalRStatusService.SendProgressUpdate(
                                        taskDescriptor.SignalRGroupName,
                                        (float)currentStep / stepsCount,
                                        $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully. No Zones found.",
                                        false);
                                }
                            }
                            break;

                        // F29 — GET_BBL_REQUIREMENT {#f29}
                        case "GET_BBL_REQUIREMENT":
                            {
                                if (!Variables.TryGetValue("mainUseFunction", out var mainUseFunctionObj) || (mainUseFunctionObj is not string))
                                {
                                    throw new Exception($"Workflow step: '{step.Name}' requires 'mainUseFunction' variable to be set. Please ensure that the 'GET_USE_FUNCTIONS' step is executed before this step.");
                                }

                                var mainUseFunction = mainUseFunctionObj as string ?? string.Empty;

                                string bblTable = step.Parameters["bblTable"];
                                string bblRequirement = step.Parameters["bblRequirement"];
                                string bblVariable = step.Parameters["bblVariable"];
                                string bblValue = await GetBBLRequirement(bblTable, mainUseFunction, bblRequirement);
                                Variables.Add(bblVariable, bblValue);
                                Logger.LogInformation("Workflow step: '{StepName}' executed successfully. BBL Requirement: '{BBLTable}:{BBLRequirement}' = '{BBLValue}'", step.Name, bblTable, bblRequirement, bblValue);

                                await SignalRStatusService.SendProgressUpdate(
                                    taskDescriptor.SignalRGroupName,
                                    (float)currentStep / stepsCount,
                                    $"(Step {currentStep}/{stepsCount}) Workflow step: '{step.Name}' executed successfully. BBL Requirement: '{bblRequirement}' = '{bblValue}'.",
                                    false);
                            }
                            break;

                        default:
                            Logger.LogError("Unknown Step Type: {StepType}.", step.Type);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "Error executing workflow step: '{StepName}'", step.Name);
                    await SignalRStatusService.SendProgressUpdate(
                        taskDescriptor.SignalRGroupName,
                        0,
                        $"Error executing workflow step: '{step.Name}'.",
                        true);
                    throw;
                }
            } // for (int i = 0; Workflow.Steps != null && i < Workflow.Steps.Count; i++)

            await SignalRStatusService.SendProgressUpdate(
                taskDescriptor.SignalRGroupName,
                1,
                $"Workflow for model '{taskDescriptor.Model}' completed successfully.",
                false);

            return true;
        }

        private Task<string> GetBBLRequirement(string bblTable, string useFunction, string bblRequirement)
        {
            // #bbl
            string bblValue = string.Empty;

            if (bblTable == "4.24")
            {
                if (bblRequirement == "heightDifferenceMeans")
                    bblValue = "100";
            }
            else if(bblTable == "4.49")
            {
                if (bblRequirement == "maximumCompartmentArea")
                    bblValue = "100"; // ?
                else if (bblRequirement == "minimumWBDBO")
                    bblValue = "60"; // ?
            }
            else if (bblTable == "4.176")
            {
                if (bblRequirement == "clearWidth")
                    bblValue = "10"; // ?
                else if (bblRequirement == "clearHeight")
                    bblValue = "10"; // ?
                else if (bblRequirement == "liftDimensions")
                    bblValue = "10"; // ?
                else if (bblRequirement == "spacesToReach")
                    bblValue = "10"; // ?
                else if (bblRequirement == "heightDifferenceMeans")
                    bblValue = "10"; // ?
            }
            else if (bblTable == "4.148B")
            {
                if (bblRequirement == "averageU")
                    bblValue = "10"; // ?
                else if (bblRequirement == "maximumU")
                    bblValue = "10"; // ?
            }

            Logger.LogInformation("Retrieved BBL Requirement: '{BBLTable}:{UseFunction}:{BBLRequirement}' = '{BBLValue}'", bblTable, useFunction, bblRequirement, bblValue);

            return Task.FromResult(bblValue);
        }

        private string ApplyShapeParameters(SHACLShape shaclShape, string shape)
        {
            foreach (var param in shaclShape.ParameterList.Where(p => p.Type == "template" && !string.IsNullOrEmpty(p.RegExpr)))
            {
                string? value = param.Value;
                if (string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(param.Name) &&
                    Variables.TryGetValue(param.Name, out var variable))
                {
                    value = variable?.ToString();
                }

                if (string.IsNullOrEmpty(value))
                {
                    throw new Exception($"SHACL shape '{shaclShape.Id}': no value for template parameter '{param.Name}' ({param.Target}).");
                }

                shape = Regex.Replace(shape, param.RegExpr, m =>
                {
                    if (!string.IsNullOrEmpty(param.RegExprGroup) && m.Groups[param.RegExprGroup].Success)
                    {
                        var group = m.Groups[param.RegExprGroup];
                        return m.Value.Substring(0, group.Index - m.Index) + value + m.Value.Substring(group.Index - m.Index + group.Length);
                    }
                    return value;
                });

                Logger.LogInformation("SHACL shape '{ShapeId}' - Template Argument: '{Target}' = '{Value}'", shaclShape.Id, param.Target, value);
            }

            return shape;
        }

        private async Task CreateSHACLViews(
            SHACLValidation? shaclValidation,
            string shaclResult)
        {
            if (TaskDescriptor == null)
            {
                throw new InvalidOperationException("Task Descriptor is not initialized.");
            }

            if (SPARQLServer == null)
            {
                throw new InvalidOperationException("SPARQL Server is not initialized.");
            }

            if (string.IsNullOrEmpty(DatasetName))
            {
                throw new InvalidOperationException("Dataset name is not initialized.");
            }

            if (string.IsNullOrEmpty(ModelDir))
            {
                throw new InvalidOperationException("Mode Directory is not initialized.");
            }

            if (shaclValidation == null)
            {
                return;
            }

            var isLinuxPlatform = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
            var fileStorage = isLinuxPlatform ? "FileStorageLinux" : "FileStorage";
            var sparqlDir = Configuration[$"{fileStorage}:SPARQLDir"]!;

            var modelPath = Path.Combine(ModelDir, TaskDescriptor.Model);

            //
            // Violation Views
            //
            bool hasViolations = shaclResult.IndexOf("sh:Violation") != -1;
            if (hasViolations)
            {
                var shaclViolationViews = shaclValidation.Views.FindAll(v => v.Type == "violation").ToList();
                if ((shaclViolationViews != null) && (shaclViolationViews.Count > 0))
                {
                    foreach (var shaclViolationView in shaclViolationViews)
                    {
                        if (shaclViolationView == null)
                        {
                            continue;
                        }

                        long owlModel = Engine.CreateModel();
                        try
                        {
                            double[]? modelBBox = null;
                            foreach (var sparqlQuery in shaclViolationView.Queries)
                            {
                                var sparqlQueryDefinition = sparqlQuery;
                                if (sparqlQueryDefinition == null)
                                {
                                    Logger.LogWarning("SHACL Violation View: '{ViewId}' has a null SPARQL query definition.", shaclViolationView.Id);
                                    continue;
                                }

                                string query = sparqlQueryDefinition.Query;
                                if (string.IsNullOrEmpty(query) && !string.IsNullOrEmpty(sparqlQueryDefinition.QueryUri))
                                {
                                    // #todo: use http source instead of local file
                                    var queryFilePath = Path.Combine(sparqlDir, sparqlQueryDefinition.QueryUri);
                                    Logger.LogInformation("Loading SPARQL query from file: '{QueryFilePath}'", queryFilePath);
                                    sparqlQueryDefinition = SPARQLQueryTurtleDeserializer.Deserialize(queryFilePath);
                                    query = sparqlQueryDefinition?.Query ?? string.Empty;
                                    Logger.LogInformation("SPARQL query loaded: '{Query}'", query);
                                }

                                if (string.IsNullOrEmpty(query))
                                {
                                    throw new Exception($"SPARQL query is empty for SHACL Validation - SPARQL Query: '{shaclValidation.Id} - {sparqlQueryDefinition!.Id}'");
                                }
                                Logger.LogInformation("SPARQL Query: '{ShapeId} - {QueryId}' - Query: '{Query}'", shaclValidation.Id, sparqlQueryDefinition!.Id, query);

                                //
                                // Template Arguments
                                //

                                var templateParam = sparqlQueryDefinition.ParameterList.FirstOrDefault(p =>
                                    p.Type == "template" &&
                                    !string.IsNullOrEmpty(p.RegExpr) &&
                                    !string.IsNullOrEmpty(p.RegExprGroup) &&
                                    !string.IsNullOrEmpty(p.Target));

                                if (templateParam != null)
                                {
                                    Logger.LogInformation(
                                        "SHACL Validation - SPARQL Query: '{ShapeId} - {QueryId}' - Template: RegExpr = '{RegExpr}', Group = '{Group}', Target = '{Target}'",
                                        shaclValidation.Id, sparqlQueryDefinition.Id, templateParam.RegExpr, templateParam.RegExprGroup, templateParam.Target);

                                    var templateArgValue = string.Join(" ",
                                        Regex.Matches(shaclResult, templateParam.RegExpr)
                                            .Select(m => $"'{m.Groups[templateParam.RegExprGroup]}'"));
                                    query = query.Replace(templateParam.Target, templateArgValue);

                                    Logger.LogInformation(
                                        "SHACL Validation - SPARQL Query: '{ShapeId} - {QueryId}' - Template Argument: '{Target}' = '{Value}'",
                                        shaclValidation.Id, sparqlQueryDefinition.Id, templateParam.Target, templateArgValue);
                                    Logger.LogInformation(
                                        "SPARQL Query: '{ShapeId} - {QueryId}' - Query: '{Query}'",
                                        shaclValidation.Id, sparqlQueryDefinition.Id, query);
                                }

                                var geometryParam = sparqlQueryDefinition.ParameterList.FirstOrDefault((p) =>
                                {
                                    if (p is SPARQLQueryParameter param)
                                    {
                                        return param.Type == "geometry";
                                    }
                                    return false;
                                });

                                if ((geometryParam != null) && !string.IsNullOrEmpty(geometryParam.Value))
                                {
                                    var queryResult = await SPARQLServer.ExecuteQueryAsync(DatasetName, query);
                                    var queryModelBBox = await SPARQLServer.RetrieveGeometry(queryResult, geometryParam.Value, owlModel);

                                    var zoomToParam = sparqlQueryDefinition.ParameterList.FirstOrDefault((p) =>
                                    {
                                        if (p is SPARQLQueryParameter param)
                                        {
                                            return param.Type == "ui" && param.Name == "zoomTo";
                                        }
                                        return false;
                                    });

                                    if (zoomToParam != null)
                                    {
                                        if (zoomToParam.Value.Equals("true", StringComparison.InvariantCultureIgnoreCase) && (queryModelBBox != null))
                                        {
                                            modelBBox = queryModelBBox;
                                        }
                                    }

                                    Logger.LogInformation("SHACL Validation - SPARQL Query: '{ShapeId} - {QueryId}' - Model Bounding Box: {ModelBBox}", shaclValidation.Id, sparqlQueryDefinition.Id, modelBBox);
                                } // foreach (var geometryQuery in shaclViolationView.Queries)
                            }

                            var shaclErrorsModel = $"shacl_errors_{Guid.NewGuid().ToString()}.bin";
                            var shaclErrorsModelPath = Path.Combine(ModelDir, shaclErrorsModel);
                            Engine.SaveModel(owlModel, shaclErrorsModelPath);

                            await SignalRStatusService.Send3DViewUpdate(
                                TaskDescriptor.SignalRGroupName,
                                new _3DViewUpdate
                                {
                                    Title = "SHACL Violations View",
                                    WorkflowId = TaskDescriptor.TaskId,
                                    Model = shaclErrorsModel,
                                    Error = false,
                                    ZoomToX1 = modelBBox != null ? modelBBox[0] : 0.0,
                                    ZoomToY1 = modelBBox != null ? modelBBox[1] : 0.0,
                                    ZoomToZ1 = modelBBox != null ? modelBBox[2] : 0.0,
                                    ZoomToX2 = modelBBox != null ? modelBBox[3] : 0.0,
                                    ZoomToY2 = modelBBox != null ? modelBBox[4] : 0.0,
                                    ZoomToZ2 = modelBBox != null ? modelBBox[5] : 0.0
                                });

                        }
                        finally
                        {
                            Engine.CloseModel(owlModel);
                        }
                    }
                } // foreach (var shaclViolationView in shaclViolationViews)
            } // if (hasViolations)

            //
            // Success Views
            //
            var shaclSuccessViews = shaclValidation.Views.FindAll(v => v.Type == "success").ToList();
            if ((shaclSuccessViews != null) && (shaclSuccessViews.Count > 0))
            {
                throw new NotImplementedException("Success Views");
            }
        }

        public Task<bool> IsGeoReferenced(string filePath)
        {
            // Add null terminator to byte arrays for P/Invoke marshaling
            var filePathBytes = Encoding.UTF8.GetBytes(filePath + "\0");
            var schemaBytes = Encoding.UTF8.GetBytes("\0");
            var sdaiModel = IFCEngine.sdaiOpenModelBN(0, filePathBytes, schemaBytes);
            if (sdaiModel == 0)
            {
                Logger.LogError("Failed to open IFC model: {FilePath}", filePath);
                return Task.FromResult(false);
            }

            double dEastings = 0.0;
            double dNorthings = 0.0;

            long owlModel = 0;
            IFCEngine.owlGetModel(sdaiModel, out owlModel);

            long sdaiAggr = IFCEngine.sdaiGetEntityExtentBN(sdaiModel, "IFCMAPCONVERSION");
            if (sdaiAggr == 0)
            {
                Logger.LogWarning("No IFCMAPCONVERSION entity found in the model.");
                return Task.FromResult(false);
            }

            IFCEngine.engiGetAggrElement(sdaiAggr, 0, IFCEngine.sdaiINSTANCE, out long sdaiIfcMapConversionInstance);
            if (sdaiIfcMapConversionInstance == 0)
            {
                Logger.LogWarning("No instance of IFCMAPCONVERSION found in the model.");
                return Task.FromResult(false);
            }

            long sdaiIfcMapConversionEntity = IFCEngine.sdaiGetInstanceType(sdaiIfcMapConversionInstance);
            if (sdaiIfcMapConversionEntity == 0)
            {
                Logger.LogWarning("Failed to get the entity type of the IFCMAPCONVERSION instance.");
                return Task.FromResult(false);
            }

            long iIndex = 0;
            long sdaiAttr = IFCEngine.engiGetEntityAttributeByIndex(
                sdaiIfcMapConversionEntity,
                iIndex++,
                false,
                true);

            while (sdaiAttr != 0)
            {
                IFCEngine.engiGetEntityArgumentName(sdaiIfcMapConversionEntity,
                    iIndex,
                    IFCEngine.sdaiSTRING,
                    out IntPtr attributeName);
                if (attributeName != IntPtr.Zero)
                {
                    string? strAttributeName = Marshal.PtrToStringAnsi(attributeName);
                    if (strAttributeName == "Eastings")
                    {
                        if (IFCEngine.sdaiGetAttrBN(sdaiIfcMapConversionInstance, strAttributeName, IFCEngine.sdaiREAL, out dEastings) == 0)
                        {
                            Logger.LogWarning("Failed to get Eastings attribute.");
                            return Task.FromResult(false);
                        }
                    }
                    else if (strAttributeName == "Northings")
                    {
                        if (IFCEngine.sdaiGetAttrBN(sdaiIfcMapConversionInstance, strAttributeName, IFCEngine.sdaiREAL, out dNorthings) == 0)
                        {
                            Logger.LogWarning("Failed to get Northings attribute.");
                            return Task.FromResult(false);
                        }
                    }
                }

                sdaiAttr = IFCEngine.engiGetEntityAttributeByIndex(
                    sdaiIfcMapConversionEntity,
                    iIndex++,
                    false,
                    true);
            } // while (sdaiAttr != 0)

            IFCEngine.sdaiCloseModel(sdaiModel);

            return Task.FromResult(true);
        }

        public bool GetGeoReference(string filePath, out double dX, out double dY)
        {
            dX = 0.0;
            dY = 0.0;

            // Add null terminator to byte arrays for P/Invoke marshaling
            var filePathBytes = Encoding.UTF8.GetBytes(filePath + "\0");
            var schemaBytes = Encoding.UTF8.GetBytes("\0");
            var sdaiModel = IFCEngine.sdaiOpenModelBN(0, filePathBytes, schemaBytes);
            if (sdaiModel == 0)
            {
                Logger.LogError("Failed to open IFC model: {FilePath}", filePath);
                return false;
            }

            double dEastings = 0.0;
            double dNorthings = 0.0;

            long owlModel = 0;
            IFCEngine.owlGetModel(sdaiModel, out owlModel);

            long sdaiAggr = IFCEngine.sdaiGetEntityExtentBN(sdaiModel, "IFCMAPCONVERSION");
            if (sdaiAggr == 0)
            {
                Logger.LogWarning("No IFCMAPCONVERSION entity found in the model.");
                return false;
            }

            IFCEngine.engiGetAggrElement(sdaiAggr, 0, IFCEngine.sdaiINSTANCE, out long sdaiIfcMapConversionInstance);
            if (sdaiIfcMapConversionInstance == 0)
            {
                Logger.LogWarning("No instance of IFCMAPCONVERSION found in the model.");
                return false;
            }

            long sdaiIfcMapConversionEntity = IFCEngine.sdaiGetInstanceType(sdaiIfcMapConversionInstance);
            if (sdaiIfcMapConversionEntity == 0)
            {
                Logger.LogWarning("Failed to get the entity type of the IFCMAPCONVERSION instance.");
                return false;
            }

            long iIndex = 0;
            long sdaiAttr = IFCEngine.engiGetEntityAttributeByIndex(
                sdaiIfcMapConversionEntity,
                iIndex++,
                false,
                true);

            while (sdaiAttr != 0)
            {
                IFCEngine.engiGetEntityArgumentName(sdaiIfcMapConversionEntity,
                    iIndex,
                    IFCEngine.sdaiSTRING,
                    out IntPtr attributeName);
                if (attributeName != IntPtr.Zero)
                {
                    string? strAttributeName = Marshal.PtrToStringAnsi(attributeName);
                    if (strAttributeName == "Eastings")
                    {
                        if (IFCEngine.sdaiGetAttrBN(sdaiIfcMapConversionInstance, strAttributeName, IFCEngine.sdaiREAL, out dEastings) == 0)
                        {
                            Logger.LogWarning("Failed to get Eastings attribute.");
                            return false;
                        }

                        dX = dEastings;
                    }
                    else if (strAttributeName == "Northings")
                    {
                        if (IFCEngine.sdaiGetAttrBN(sdaiIfcMapConversionInstance, strAttributeName, IFCEngine.sdaiREAL, out dNorthings) == 0)
                        {
                            Logger.LogWarning("Failed to get Northings attribute.");
                            return false;
                        }

                        dY = dNorthings;
                    }
                }

                sdaiAttr = IFCEngine.engiGetEntityAttributeByIndex(
                    sdaiIfcMapConversionEntity,
                    iIndex++,
                    false,
                    true);
            } // while (sdaiAttr != 0)

            IFCEngine.sdaiCloseModel(sdaiModel);

            return true;
        }

        private string FormatXML(string xml)
        {
            try
            {
                // Format XML with indentation
                var xmlDoc = new System.Xml.XmlDocument();
                xmlDoc.LoadXml(xml);

                var settings = new System.Xml.XmlWriterSettings
                {
                    Indent = true,
                    IndentChars = "  ",
                    NewLineChars = "\n",
                    NewLineHandling = System.Xml.NewLineHandling.Replace,
                    OmitXmlDeclaration = false
                };

                using var stringWriter = new System.IO.StringWriter();
                using var xmlWriter = System.Xml.XmlWriter.Create(stringWriter, settings);
                xmlDoc.Save(xmlWriter);

                return stringWriter.ToString();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error formatting XML.");
                return xml; // Return the original XML if formatting fails
            }
        }
        #endregion

        #region Properties
        // _Workflow Properties
        public override string Name => "VNG";
        public override string Description => "VNG Workflow";
        public override SPARQL.Server? SPARQLServer { get; protected set; } = null;

        private TaskDescriptor? TaskDescriptor { get; set; } = null;        
        private string DatasetName { get; set; } = string.Empty;
        private IDictionary<string, string> SPARQLQueries { get; set; } = new Dictionary<string, string>();
        private string ModelDir { get; set; } = string.Empty;
        #endregion

    }
}
