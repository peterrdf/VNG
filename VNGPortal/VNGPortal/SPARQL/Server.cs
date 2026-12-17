using RDF;
using System.Net;
using VDS.RDF.Parsing;
using VDS.RDF.Query;

namespace VNGPortal.SPARQL
{
    public class Server
    {
        #region Constants
        private readonly string _sparqlEndpoint = "http://vngtriplestore:3030/"; // Docker container name for Fuseki server
        //private readonly string _sparqlEndpoint = "http://localhost:3030/"; // Windows local development
        private readonly string _user = "admin";
        private readonly string _password = "admin123";
        #endregion

        #region Fields
        private readonly ILogger _logger;
        #endregion

        public Server(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public bool CreateDataset(string datasetName)
        {
            try
            {
                // Attempt to delete the dataset if it exists
                DeleteDataset(datasetName);

                using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };

                var requestUri = $"{_sparqlEndpoint}$/datasets";
                var byteArray = System.Text.Encoding.ASCII.GetBytes($"{_user}:{_password}");
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

                // Create the assembler configuration
                var assemblerConfig = $@"@prefix :        <#> .
@prefix fuseki:  <http://jena.apache.org/fuseki#> .
@prefix rdf:     <http://www.w3.org/1999/02/22-rdf-syntax-ns#> .
@prefix rdfs:    <http://www.w3.org/2000/01/rdf-schema#> .
@prefix tdb2:    <http://jena.apache.org/2016/tdb#> .
@prefix ja:      <http://jena.hpl.hp.com/2005/11/Assembler#> .
@prefix shacl:   <http://www.w3.org/ns/shacl#> .

:service rdf:type fuseki:Service ;
    fuseki:name ""{datasetName}"" ;
    fuseki:endpoint [ fuseki:operation fuseki:query ] ;
    fuseki:endpoint [ fuseki:operation fuseki:update ] ;
    fuseki:endpoint [ fuseki:operation fuseki:gsp-rw ] ;
    fuseki:endpoint [ fuseki:operation fuseki:shacl ;
                     fuseki:name ""shacl"" ] ;
    fuseki:dataset :dataset .

:dataset rdf:type tdb2:DatasetTDB ;
    tdb2:location ""{datasetName}"" .
";

                // Create multipart/form-data content
                using var content = new MultipartFormDataContent();
                var fileContent = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(assemblerConfig));
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
                content.Add(fileContent, "file", $"{datasetName}-assembler.ttl");

                var response = client.PostAsync(requestUri, content).Result;

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Dataset '{DatasetName}' created successfully with SHACL support.", datasetName);
                    return true;
                }
                else
                {
                    _logger.LogError("Failed to create dataset '{DatasetName}'. Status code: {StatusCode}", datasetName, response.StatusCode);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while creating dataset '{DatasetName}'", datasetName);
                return false;
            }
        }

        public bool DeleteDataset(string datasetName)
        {
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
                var byteArray = System.Text.Encoding.ASCII.GetBytes($"{_user}:{_password}");
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

                // First, drop all graphs to clear the data
                var updateUri = $"{_sparqlEndpoint}{datasetName}";
                var dropAllQuery = "DROP ALL";
                var updateContent = new StringContent($"update={Uri.EscapeDataString(dropAllQuery)}", System.Text.Encoding.UTF8, "application/x-www-form-urlencoded");

                var dropResponse = client.PostAsync(updateUri, updateContent).Result;
                if (dropResponse.IsSuccessStatusCode)
                {
                    _logger.LogInformation("All graphs dropped from dataset '{DatasetName}'.", datasetName);
                }
                else
                {
                    _logger.LogWarning("Failed to drop graphs from dataset '{DatasetName}'. Status code: {StatusCode}", datasetName, dropResponse.StatusCode);
                }

                // Then delete the dataset from Fuseki
                var requestUri = $"{_sparqlEndpoint}$/datasets/{datasetName}";
                var response = client.DeleteAsync(requestUri).Result;

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Dataset '{DatasetName}' deleted from Fuseki server.", datasetName);
                    return true;
                }
                else
                {
                    _logger.LogError("Failed to delete dataset '{DatasetName}'. Status code: {StatusCode}", datasetName, response.StatusCode);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while deleting dataset '{DatasetName}'", datasetName);
                return false;
            }
        }

        public bool AddData(string datasetName, List<string> ttlFiles)
        {
            try
            {
                foreach (var ttlFile in ttlFiles)
                {
                    if (!File.Exists(ttlFile))
                    {
                        _logger.LogWarning("TTL file '{TTLFile}' not found. Skipping.", ttlFile);
                        continue;
                    }

                    using var handler = new HttpClientHandler
                    {
                        AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
                    };
                    using var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(30) };

                    // Use Basic Authentication header
                    var byteArray = System.Text.Encoding.ASCII.GetBytes($"{_user}:{_password}");
                    client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

                    var requestUri = $"{_sparqlEndpoint}{datasetName}/";

                    using var content = new MultipartFormDataContent();

                    using var fileStream = File.OpenRead(ttlFile);
                    var streamContent = new StreamContent(fileStream);
                    streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
                    content.Add(streamContent, "files[]", Path.GetFileName(ttlFile));

                    var response = client.PostAsync(requestUri, content).Result;
                    if (response.IsSuccessStatusCode)
                    {
                        _logger.LogInformation("Data from file '{TTLFile}' added to dataset '{DatasetName}' successfully.", ttlFile, datasetName);
                    }
                    else
                    {
                        var responseBody = response.Content.ReadAsStringAsync().Result;
                        _logger.LogError("Failed to add data from file '{TTLFile}' to dataset '{DatasetName}'. Status code: {StatusCode}, Response: {Response}", ttlFile, datasetName, response.StatusCode, responseBody);
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while adding data to dataset '{DatasetName}'.", datasetName);
                return false;
            }
        }

        public async Task<bool> ExecuteInsertAsync(string datasetName, string query)
        {
            try
            {
                _logger.LogInformation("Executing insert into dataset '{DatasetName}' with query: {Query}", datasetName, query);

                var updateUri = $"{_sparqlEndpoint}{datasetName}";

                using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };

                // Add basic authentication
                var byteArray = System.Text.Encoding.ASCII.GetBytes($"{_user}:{_password}");
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

                // Send as SPARQL Update
                var content = new StringContent($"update={Uri.EscapeDataString(query)}", System.Text.Encoding.UTF8, "application/x-www-form-urlencoded");

                var response = await client.PostAsync(updateUri, content);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Insert executed successfully.");
                    return true;
                }
                else
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    throw new Exception($"Insert failed. Status code: {response.StatusCode}, Response: {responseBody}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while insetting into dataset '{DatasetName}'", datasetName);
                throw;
            }
        }

        public async Task<string> ExecuteSHACLAsync(string datasetName, string graph, string shacl)
        {
            try
            {
                _logger.LogInformation("Executing SHACL validation on dataset '{DatasetName}' for graph '{Graph}'", datasetName, graph);

                var shaclUri = $"{_sparqlEndpoint}{datasetName}/shacl?graph={Uri.EscapeDataString(graph)}";

                using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };

                // Add basic authentication
                var byteArray = System.Text.Encoding.ASCII.GetBytes($"{_user}:{_password}");
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

                // Send as SPARQL Update
                var content = new StringContent(shacl, System.Text.Encoding.UTF8, "text/turtle");

                var response = await client.PostAsync(shaclUri, content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Validation executed successfully.");
                    return responseBody;
                }
                else
                {
                    throw new Exception($"Validation failed. Status code: {response.StatusCode}, Response: {responseBody}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while validating dataset '{DatasetName}'", datasetName);
                throw;
            }
        }

        public async Task<SparqlResultSet> ExecuteQueryAsync(string datasetName, string query)
        {
            try
            {
                _logger.LogInformation("Executing query on dataset '{DatasetName}': {Query}", datasetName, query);

                var queryUri = $"{_sparqlEndpoint}{datasetName}?query={Uri.EscapeDataString(query)}";
                using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };

                // Add basic authentication
                var byteArray = System.Text.Encoding.ASCII.GetBytes($"{_user}:{_password}");
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));
                client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/sparql-results+json"));

                var response = await client.GetAsync(queryUri);
                var responseBody = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode)
                {
                    var parser = new SparqlJsonParser();
                    using var reader = new StringReader(responseBody);
                    var results = new SparqlResultSet();
                    parser.Load(results, reader);
                    return results;
                }
                else
                {
                    throw new Exception($"Query failed. Status code: {response.StatusCode}, Response: {responseBody}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while querying dataset '{DatasetName}'", datasetName);
                throw;
            }
        }

        public async Task<double[]?> RetrieveGeometry(SparqlResultSet resultSet, string geometryField, long owlModel)
        {
            if (resultSet.Count == 0)
            {
                return await Task.FromResult<double[]?>(null);
            }

            try
            {
                // X/Y/Z min/max values for the entire model
                double[] modelBBox = { double.MaxValue, double.MaxValue, double.MaxValue, double.MinValue, double.MinValue, double.MinValue };
                var modelBBoxValid = false;

                var resultId = Guid.NewGuid().ToString();
                foreach (SparqlResult result in resultSet)
                {
                    var base64Data = result[geometryField]?.ToString();
                    if (string.IsNullOrEmpty(base64Data))
                    {
                        continue;
                    }

                    var typeIndex = base64Data.LastIndexOf("^^");
                    if (typeIndex > 0)
                    {
                        base64Data = base64Data.Substring(0, typeIndex);
                    }

                    var modelPath = Path.Combine(Path.GetTempPath(), $"temp_{resultId}.bin");
                    File.WriteAllBytes(modelPath, Convert.FromBase64String(base64Data));
                    long owlInstance = Engine.ImportModel(owlModel, modelPath);

                    double[]? transformationMatrix = null;
                    double[] startVector = new double[3];
                    double[] endVector = new double[3];
#pragma warning disable CS8604, CS8600 // Possible null reference argument.
                    if (RDF.Engine.GetBoundingBox(owlInstance, transformationMatrix, startVector, endVector))
#pragma warning restore CS8604 // Possible null reference argument.
                    {
                        modelBBox[0] = Math.Min(modelBBox[0], startVector[0]);
                        modelBBox[1] = Math.Min(modelBBox[1], startVector[1]);
                        modelBBox[2] = Math.Min(modelBBox[2], startVector[2]);                        
                        
                        modelBBox[3] = Math.Max(modelBBox[3], endVector[0]);
                        modelBBox[4] = Math.Max(modelBBox[4], endVector[1]);
                        modelBBox[5] = Math.Max(modelBBox[5], endVector[2]);

                        modelBBoxValid = true;
                    }

                    File.Delete(modelPath);
                }

                return await Task.FromResult(modelBBoxValid ? modelBBox : null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing results from SPARQL query.");
                throw;
            }
        }

        public async Task<string?> RetrieveValue(SparqlResultSet resultSet, string valueField, long owlModel)
        {
            ArgumentNullException.ThrowIfNull(resultSet);
            ArgumentException.ThrowIfNullOrWhiteSpace(valueField);

            return await Task.Run(() =>
            {
                foreach (var result in resultSet)
                {
                    if (!result.TryGetValue(valueField, out var node) || node == null)
                    {
                        continue;
                    }

                    // Return the first bound value only
                    return node switch
                    {
                        VDS.RDF.ILiteralNode literal => literal.Value,
                        VDS.RDF.IUriNode uriNode => uriNode.Uri.ToString(),
                        _ => node.ToString()
                    };
                }

                _logger.LogWarning("Field '{ValueField}' not found in result set for OWL model {OwlModel}.", valueField, owlModel);

                return null;
            });
        }

        public async Task<List<string>?> RetrieveValues(SparqlResultSet resultSet, string valueField)
        {
            ArgumentNullException.ThrowIfNull(resultSet);
            ArgumentException.ThrowIfNullOrWhiteSpace(valueField);

            return await Task.Run(() =>
            {
                List<string> values = new();
                foreach (var result in resultSet)
                {
                    if (!result.TryGetValue(valueField, out var node) || node == null)
                    {
                        continue;
                    }
                    
                    var value = node switch
                    {
                        VDS.RDF.ILiteralNode literal => literal.Value,
                        VDS.RDF.IUriNode uriNode => uriNode.Uri.ToString(),
                        _ => node.ToString()
                    };

                    values.Add(node.ToString());
                }

                if (values.Count > 0)
                {
                    return values;
                }

                _logger.LogWarning("Field '{ValueField}' not found in result set.", valueField);

                return null;
            });
        }
    }
}
