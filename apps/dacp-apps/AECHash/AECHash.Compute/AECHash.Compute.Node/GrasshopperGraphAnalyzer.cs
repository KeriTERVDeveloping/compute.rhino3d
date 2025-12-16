using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Grasshopper.Kernel;

namespace LaciServer
{
    public class GrasshopperGraphAnalyzer
    {
        private GH_Document _document;
        private int _maxDepth = int.MaxValue;
        private List<string> _warnings = new List<string>();

        public GraphAnalysisResult Result { get; private set; }

        public GraphAnalysisResult AnalyzeDocument(GH_Document document, int? maxDepth = null)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            _document = document;
            _maxDepth = maxDepth ?? int.MaxValue;
            _warnings.Clear();

            Result = new GraphAnalysisResult();
            Result.Stats = new GraphStatistics();

            try
            {
                GetAllComponentInventory();
                GetConnectionMap();
                IdentifyMainInputs();
                IdentifyMainOutputs();
                TraceDataFlows();
                ValidateGraph();
                GenerateDetailedLog();
                Result.Success = true;
            }
            catch (Exception ex)
            {
                Result.Success = false;
                Result.ErrorMessage = ex.Message;
                _warnings.Add("Analysis failed: " + ex.Message);
            }

            Result.Warnings = _warnings;
            return Result;
        }

        public string GetJsonResult()
        {
            return SerializeToJson(Result);
        }

        public string GetHierarchicalDisplay()
        {
            return GenerateHierarchicalString();
        }

        private void GetAllComponentInventory()
        {
            var allComps = _document.Objects.OfType<GH_Component>().ToList();
            Result.AllComponents = new List<ComponentNode>();

            foreach (var comp in allComps)
            {
                var node = new ComponentNode();
                node.Name = comp.Name;
                node.InstanceId = comp.InstanceGuid.ToString();
                node.ComponentType = comp.GetType().Name;
                node.InputCount = comp.Params.Input.Count;
                node.OutputCount = comp.Params.Output.Count;
                node.FreeInputsCount = comp.Params.Input.Count(inp => inp.SourceCount == 0);
                node.FreeOutputsCount = comp.Params.Output.Count(outp => outp.Recipients.Count == 0);
                node.Inputs = new List<InputParam>();
                node.Outputs = new List<OutputParam>();

                foreach (var inp in comp.Params.Input)
                {
                    var param = new InputParam();
                    param.Name = inp.Name;
                    param.NickName = inp.NickName;
                    param.TypeName = inp.TypeName;
                    param.IsConnected = inp.SourceCount > 0;
                    param.ConnectionCount = inp.SourceCount;
                    node.Inputs.Add(param);
                }

                foreach (var outp in comp.Params.Output)
                {
                    var param = new OutputParam();
                    param.Name = outp.Name;
                    param.NickName = outp.NickName;
                    param.TypeName = outp.TypeName;
                    param.IsFree = outp.Recipients.Count == 0;
                    param.RecipientCount = outp.Recipients.Count;
                    node.Outputs.Add(param);
                }

                Result.AllComponents.Add(node);
            }

            Result.Stats.TotalComponents = allComps.Count;
        }

        private void GetConnectionMap()
        {
            Result.AllConnections = new List<ComponentConnection>();

            foreach (var comp in _document.Objects.OfType<GH_Component>())
            {
                // Guard against null comp
                if (comp == null) continue;
                if (comp.Params == null) continue;
                if (comp.Params.Input == null) continue;

                foreach (var param in comp.Params.Input)
                {
                    // Guard against null param
                    if (param == null) continue;

                    // Guard against null Sources
                    var sources = param.Sources ?? Enumerable.Empty<IGH_Param>();
                    if (sources.Count() == 0) continue;

                    foreach (var source in sources)
                    {
                        if (source == null) continue;

                        try
                        {
                            // Safely try to get source component
                            var sourceComp = GetFirstSourceComponent(source);
                            if (sourceComp != null)
                            {
                                var conn = new ComponentConnection();
                                conn.SourceComponent = sourceComp.Name ?? "Unknown";
                                conn.SourceComponentId = sourceComp.InstanceGuid.ToString();
                                conn.SourceOutput = source.NickName ?? "Unknown";
                                conn.TargetComponent = comp.Name ?? "Unknown";
                                conn.TargetComponentId = comp.InstanceGuid.ToString();
                                conn.TargetInput = param.NickName ?? "Unknown";
                                conn.DataType = source.TypeName ?? "Unknown";
                                Result.AllConnections.Add(conn);
                            }
                            else
                            {
                                // Log skipped connection
                                string msg = "WARN: Skipped connection - could not resolve source component for " + param.Name;
                                _warnings.Add(msg);
                            }
                        }
                        catch (Exception ex)
                        {
                            // Log exceptions instead of silently skipping
                            string msg = "WARN: Exception while tracing connection: " + ex.GetType().Name + " - " + ex.Message;
                            _warnings.Add(msg);
                        }
                    }
                }
            }

            Result.Stats.ConnectedPairs = Result.AllConnections.Count;
        }

        /// <summary>
        /// Safely get the top-level GH_Component that is the source for the given parameter.
        /// Returns null if no valid source component can be found.
        /// </summary>
        private static GH_Component GetFirstSourceComponent(IGH_Param param)
        {
            if (param == null) return null;

            try
            {
                // Try Attributes -> GetTopLevel (property, not method) -> DocObject path safely
                var attrs = param.Attributes;
                if (attrs == null) return null;

                var topLevel = attrs.GetTopLevel;
                if (topLevel == null) return null;

                var docObj = topLevel.DocObject;
                if (docObj is GH_Component comp)
                    return comp;

                return null;
            }
            catch (Exception)
            {
                // Do not rethrow; return null and let caller log warning
                return null;
            }
        }

        private void IdentifyMainInputs()
        {
            Result.MainInputs = new List<ComponentNode>();

            foreach (var comp in Result.AllComponents)
            {
                bool allInputsFree = comp.Inputs.All(inp => !inp.IsConnected);
                if (allInputsFree && comp.Inputs.Count > 0)
                {
                    Result.MainInputs.Add(comp);
                }
            }
        }

        private void IdentifyMainOutputs()
        {
            Result.MainOutputs = new List<ComponentNode>();

            foreach (var comp in Result.AllComponents)
            {
                bool allOutputsFree = comp.Outputs.All(outp => outp.IsFree);
                if (allOutputsFree && comp.Outputs.Count > 0)
                {
                    Result.MainOutputs.Add(comp);
                }
            }
        }

        private void TraceDataFlows()
        {
            Result.DataFlows = new List<DataFlowPath>();

            foreach (var input in Result.MainInputs)
            {
                var path = new List<string>();
                var names = new List<string>();
                path.Add(input.InstanceId);
                names.Add(input.Name);
                TracePathsFromComponent(input, path, names, 0);
            }
        }

        private void TracePathsFromComponent(ComponentNode current, List<string> path, List<string> names, int depth)
        {
            if (depth >= _maxDepth)
                return;

            var outgoingConnections = Result.AllConnections
                .Where(c => c.SourceComponentId == current.InstanceId)
                .ToList();

            if (outgoingConnections.Count == 0)
            {
                var flow = new DataFlowPath();
                flow.ComponentChain = new List<string>(names);
                flow.ComponentIds = new List<string>(path);
                flow.IsTerminal = true;
                Result.DataFlows.Add(flow);
                return;
            }

            foreach (var conn in outgoingConnections)
            {
                var nextComp = Result.AllComponents.FirstOrDefault(c => c.InstanceId == conn.TargetComponentId);
                if (nextComp != null && !path.Contains(nextComp.InstanceId))
                {
                    var newPath = new List<string>(path);
                    newPath.Add(nextComp.InstanceId);
                    var newNames = new List<string>(names);
                    newNames.Add(nextComp.Name);
                    TracePathsFromComponent(nextComp, newPath, newNames, depth + 1);
                }
                else if (nextComp != null && path.Contains(nextComp.InstanceId))
                {
                    string msg = "WARNING: Potential cycle detected: " + string.Join(" -> ", names) + " -> " + nextComp.Name;
                    _warnings.Add(msg);
                }
            }
        }

        private void ValidateGraph()
        {
            var visited = new HashSet<string>();
            var recursionStack = new HashSet<string>();

            foreach (var comp in Result.AllComponents)
            {
                if (!visited.Contains(comp.InstanceId))
                {
                    if (HasCycle(comp, visited, recursionStack))
                    {
                        Result.HasCycles = true;
                        _warnings.Add("ERROR: Cycle detected in graph involving: " + comp.Name);
                    }
                }
            }

            var allConnectedIds = new HashSet<string>();
            foreach (var conn in Result.AllConnections)
            {
                allConnectedIds.Add(conn.SourceComponentId);
                allConnectedIds.Add(conn.TargetComponentId);
            }

            var disconnected = Result.AllComponents
                .Where(c => !allConnectedIds.Contains(c.InstanceId) && c.Inputs.Count > 0 && c.Outputs.Count > 0)
                .ToList();

            if (disconnected.Count > 0)
            {
                Result.DisconnectedComponents = disconnected;
                _warnings.Add("WARNING: Found " + disconnected.Count + " disconnected components");
            }

            if (Result.DataFlows.Count > 0)
            {
                Result.Stats.AnalyzedLevel = Result.DataFlows.Max(d => d.ComponentChain.Count);
            }
            else
            {
                Result.Stats.AnalyzedLevel = 0;
            }
        }

        private bool HasCycle(ComponentNode node, HashSet<string> visited, HashSet<string> recursionStack)
        {
            visited.Add(node.InstanceId);
            recursionStack.Add(node.InstanceId);

            var neighbors = Result.AllConnections
                .Where(c => c.SourceComponentId == node.InstanceId)
                .Select(c => c.TargetComponentId)
                .ToList();

            foreach (var neighborId in neighbors)
            {
                if (!visited.Contains(neighborId))
                {
                    var neighbor = Result.AllComponents.FirstOrDefault(c => c.InstanceId == neighborId);
                    if (neighbor != null && HasCycle(neighbor, visited, recursionStack))
                        return true;
                }
                else if (recursionStack.Contains(neighborId))
                {
                    return true;
                }
            }

            recursionStack.Remove(node.InstanceId);
            return false;
        }

        private void GenerateDetailedLog()
        {
            var sb = new StringBuilder();

            sb.AppendLine("GRASSHOPPER GRAPH ANALYSIS REPORT");
            sb.AppendLine("=====================================================================");

            sb.AppendLine("\nCOMPONENT INVENTORY");
            sb.AppendLine("-----------------------------------------------------");
            for (int i = 0; i < Result.AllComponents.Count; i++)
            {
                var comp = Result.AllComponents[i];
                sb.AppendLine("[" + (i + 1) + "] " + comp.Name);
                sb.AppendLine("    Type: " + comp.ComponentType);
                sb.AppendLine("    Inputs: " + comp.InputCount + " (" + comp.FreeInputsCount + " unconnected)");
                sb.AppendLine("    Outputs: " + comp.OutputCount + " (" + comp.FreeOutputsCount + " unconnected)");

                bool isInput = Result.MainInputs.Any(c => c.InstanceId == comp.InstanceId);
                bool isOutput = Result.MainOutputs.Any(c => c.InstanceId == comp.InstanceId);

                if (isInput)
                    sb.AppendLine("    Status: MAIN INPUT");
                else if (isOutput)
                    sb.AppendLine("    Status: MAIN OUTPUT");
                else
                    sb.AppendLine("    Status: PROCESSING");
            }

            sb.AppendLine("\nCONNECTION MAP");
            sb.AppendLine("-----------------------------------------------------");
            if (Result.AllConnections.Count == 0)
            {
                sb.AppendLine("(No connections)");
            }
            else
            {
                foreach (var conn in Result.AllConnections)
                {
                    sb.AppendLine(conn.SourceComponent + "." + conn.SourceOutput + " -> " + conn.TargetComponent + "." + conn.TargetInput);
                }
            }

            sb.AppendLine("\nDATA FLOW PATHS");
            sb.AppendLine("-----------------------------------------------------");
            for (int i = 0; i < Result.DataFlows.Count; i++)
            {
                var path = Result.DataFlows[i];
                sb.AppendLine("PATH " + (i + 1) + ": " + string.Join(" -> ", path.ComponentChain));
            }

            sb.AppendLine("\nSTATISTICS");
            sb.AppendLine("-----------------------------------------------------");
            sb.AppendLine("Total Components: " + Result.Stats.TotalComponents);
            sb.AppendLine("Connections: " + Result.Stats.ConnectedPairs);
            sb.AppendLine("Max Flow Depth: " + Result.Stats.AnalyzedLevel);
            sb.AppendLine("Main Inputs: " + Result.MainInputs.Count);
            sb.AppendLine("Main Outputs: " + Result.MainOutputs.Count);

            if (_warnings.Count > 0)
            {
                sb.AppendLine("\nWARNINGS AND ISSUES");
                sb.AppendLine("-----------------------------------------------------");
                foreach (var warning in _warnings)
                {
                    sb.AppendLine(warning);
                }
            }

            Result.DetailedLog = sb.ToString();
        }

        private string SerializeToJson(GraphAnalysisResult result)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"success\": " + (result.Success ? "true" : "false") + ",");
            sb.AppendLine("  \"timestamp\": \"" + DateTime.Now.ToString("o") + "\",");

            sb.AppendLine("  \"stats\": {");
            sb.AppendLine("    \"totalComponents\": " + result.Stats.TotalComponents + ",");
            sb.AppendLine("    \"connections\": " + result.Stats.ConnectedPairs + ",");
            sb.AppendLine("    \"maxFlowDepth\": " + result.Stats.AnalyzedLevel + ",");
            sb.AppendLine("    \"mainInputs\": " + result.MainInputs.Count + ",");
            sb.AppendLine("    \"mainOutputs\": " + result.MainOutputs.Count);
            sb.AppendLine("  },");

            sb.AppendLine("  \"mainInputs\": [");
            for (int i = 0; i < result.MainInputs.Count; i++)
            {
                var comp = result.MainInputs[i];
                sb.Append("    { \"name\": \"" + EscapeJson(comp.Name) + "\", \"id\": \"" + comp.InstanceId + "\" }");
                if (i < result.MainInputs.Count - 1) sb.Append(",");
                sb.AppendLine();
            }
            sb.AppendLine("  ],");

            sb.AppendLine("  \"mainOutputs\": [");
            for (int i = 0; i < result.MainOutputs.Count; i++)
            {
                var comp = result.MainOutputs[i];
                sb.Append("    { \"name\": \"" + EscapeJson(comp.Name) + "\", \"id\": \"" + comp.InstanceId + "\" }");
                if (i < result.MainOutputs.Count - 1) sb.Append(",");
                sb.AppendLine();
            }
            sb.AppendLine("  ],");

            sb.AppendLine("  \"warnings\": [");
            for (int i = 0; i < result.Warnings.Count; i++)
            {
                sb.Append("    \"" + EscapeJson(result.Warnings[i]) + "\"");
                if (i < result.Warnings.Count - 1) sb.Append(",");
                sb.AppendLine();
            }
            sb.AppendLine("  ]");

            if (!string.IsNullOrEmpty(result.ErrorMessage))
            {
                sb.AppendLine(",");
                sb.AppendLine("  \"error\": \"" + EscapeJson(result.ErrorMessage) + "\"");
            }

            sb.AppendLine("}");
            return sb.ToString();
        }

        private string GenerateHierarchicalString()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=====================================================================");
            sb.AppendLine("GRASSHOPPER GRAPH ANALYSIS");
            sb.AppendLine("=====================================================================");

            sb.AppendLine("\nMAIN INPUTS");
            foreach (var comp in Result.MainInputs)
            {
                sb.AppendLine("  [INPUT] " + comp.Name);
                foreach (var inp in comp.Inputs)
                {
                    sb.AppendLine("    - " + inp.NickName + " [" + inp.TypeName + "]");
                }
            }

            sb.AppendLine("\nPROCESSING CHAIN");
            for (int i = 0; i < Result.DataFlows.Count; i++)
            {
                var flow = Result.DataFlows[i];
                sb.AppendLine("  Path " + (i + 1) + ": " + string.Join(" -> ", flow.ComponentChain));
            }

            sb.AppendLine("\nMAIN OUTPUTS");
            foreach (var comp in Result.MainOutputs)
            {
                sb.AppendLine("  [OUTPUT] " + comp.Name);
                foreach (var outp in comp.Outputs)
                {
                    sb.AppendLine("    - " + outp.NickName + " [" + outp.TypeName + "]");
                }
            }

            sb.AppendLine("\nSTATS: " + Result.Stats.TotalComponents + " components, " + Result.Stats.ConnectedPairs + " connections");

            return sb.ToString();
        }

        private static string EscapeJson(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
        }
    }

    public class GraphAnalysisResult
    {
        public bool Success { get; set; } = false;
        public string ErrorMessage { get; set; } = "";
        public List<string> Warnings { get; set; } = new List<string>();
        public List<ComponentNode> AllComponents { get; set; } = new List<ComponentNode>();
        public List<ComponentNode> MainInputs { get; set; } = new List<ComponentNode>();
        public List<ComponentNode> MainOutputs { get; set; } = new List<ComponentNode>();
        public List<ComponentConnection> AllConnections { get; set; } = new List<ComponentConnection>();
        public List<DataFlowPath> DataFlows { get; set; } = new List<DataFlowPath>();
        public List<ComponentNode> DisconnectedComponents { get; set; } = new List<ComponentNode>();
        public GraphStatistics Stats { get; set; } = new GraphStatistics();
        public bool HasCycles { get; set; } = false;
        public string DetailedLog { get; set; } = "";
    }

    public class ComponentNode
    {
        public string Name { get; set; }
        public string InstanceId { get; set; }
        public string ComponentType { get; set; }
        public int InputCount { get; set; }
        public int OutputCount { get; set; }
        public int FreeInputsCount { get; set; }
        public int FreeOutputsCount { get; set; }
        public List<InputParam> Inputs { get; set; } = new List<InputParam>();
        public List<OutputParam> Outputs { get; set; } = new List<OutputParam>();
    }

    public class InputParam
    {
        public string Name { get; set; }
        public string NickName { get; set; }
        public string TypeName { get; set; }
        public bool IsConnected { get; set; }
        public int ConnectionCount { get; set; }
    }

    public class OutputParam
    {
        public string Name { get; set; }
        public string NickName { get; set; }
        public string TypeName { get; set; }
        public bool IsFree { get; set; }
        public int RecipientCount { get; set; }
    }

    public class ComponentConnection
    {
        public string SourceComponent { get; set; }
        public string SourceComponentId { get; set; }
        public string SourceOutput { get; set; }
        public string TargetComponent { get; set; }
        public string TargetComponentId { get; set; }
        public string TargetInput { get; set; }
        public string DataType { get; set; }
    }

    public class DataFlowPath
    {
        public List<string> ComponentChain { get; set; } = new List<string>();
        public List<string> ComponentIds { get; set; } = new List<string>();
        public bool IsTerminal { get; set; } = false;
    }

    public class GraphStatistics
    {
        public int TotalComponents { get; set; }
        public int ConnectedPairs { get; set; }
        public int AnalyzedLevel { get; set; }
    }
}
