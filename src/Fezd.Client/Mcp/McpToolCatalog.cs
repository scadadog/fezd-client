using System;
using System.Collections.Generic;

namespace Fezd.Client.Mcp
{
    public sealed class McpToolSpec
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string MinScope { get; set; }
        public string Operation { get; set; }
        public string InputSchemaJson { get; set; }
    }

    /// <summary>
    /// MCP tools exposed by <c>fezd-client mcp</c>. Filtered by license scopes
    /// and gateway <c>profile.operations</c>. Control tools stay off unless
    /// <c>--allow-control</c>.
    /// </summary>
    public static class McpToolCatalog
    {
        public const string ScopeRead = "read";
        public const string ScopeWrite = "write";
        public const string ScopeControl = "control";

        private static readonly McpToolSpec[] Tools =
        {
            Tool("whoami", "Return the verified license token id and granted scopes.",
                ScopeRead, null, "{\"type\":\"object\",\"properties\":{}}"),
            Tool("profile", "Return the connected gateway vendor, toolchain, platforms, and operations.",
                ScopeRead, null, "{\"type\":\"object\",\"properties\":{}}"),
            Tool("doctor", "Run gateway host diagnostics (Control Expert, UDE, optional simulator).",
                ScopeRead, "doctor",
                "{\"type\":\"object\",\"properties\":{\"simulator\":{\"type\":\"boolean\"},\"target\":{\"type\":\"string\"},\"port\":{\"type\":\"integer\"},\"testProject\":{\"type\":\"string\"}}}"),
            Tool("simulator_status", "Report whether the gateway-hosted PLC simulator is running.",
                ScopeRead, "simulator", "{\"type\":\"object\",\"properties\":{}}"),
            Tool("tags_read", "Read located %M/%MW tags over Modbus TCP on the simulator or PLC.",
                ScopeRead, "tags",
                "{\"type\":\"object\",\"properties\":{\"address\":{\"type\":\"string\"},\"type\":{\"type\":\"string\"},\"tags\":{\"type\":\"string\",\"description\":\"Comma list, e.g. MotorRun,%MW2:REAL\"},\"host\":{\"type\":\"string\"},\"port\":{\"type\":\"integer\"}}}"),
            Tool("job_status", "Poll a build/export job by id.",
                ScopeRead, "build",
                "{\"type\":\"object\",\"properties\":{\"jobId\":{\"type\":\"string\"}},\"required\":[\"jobId\"]}"),
            Tool("session_status", "Poll a deploy session by id.",
                ScopeRead, "deploy",
                "{\"type\":\"object\",\"properties\":{\"sessionId\":{\"type\":\"string\"}},\"required\":[\"sessionId\"]}"),
            Tool("build", "Upload a project archive and rebuild on the gateway.",
                ScopeWrite, "build",
                "{\"type\":\"object\",\"properties\":{\"zefPath\":{\"type\":\"string\"},\"out\":{\"type\":\"string\"},\"stu\":{\"type\":\"boolean\"}},\"required\":[\"zefPath\"]}"),
            Tool("export", "Upload a project archive and export .stu/.sta artifacts.",
                ScopeWrite, "export",
                "{\"type\":\"object\",\"properties\":{\"zefPath\":{\"type\":\"string\"},\"out\":{\"type\":\"string\"},\"stu\":{\"type\":\"boolean\"},\"sta\":{\"type\":\"boolean\"}},\"required\":[\"zefPath\"]}"),
            Tool("deploy", "Upload and deploy to the simulator or PLC (Control scope; requires --allow-control).",
                ScopeControl, "deploy",
                "{\"type\":\"object\",\"properties\":{\"zefPath\":{\"type\":\"string\"},\"simulator\":{\"type\":\"boolean\"},\"target\":{\"type\":\"string\"},\"run\":{\"type\":\"boolean\"},\"force\":{\"type\":\"boolean\"}},\"required\":[\"zefPath\"]}"),
            Tool("cancel", "Cancel a queued or running deploy session.",
                ScopeControl, "deploy",
                "{\"type\":\"object\",\"properties\":{\"sessionId\":{\"type\":\"string\"}},\"required\":[\"sessionId\"]}"),
            Tool("simulator_stop", "Stop the gateway-hosted PLC simulator (Control scope; requires --allow-control).",
                ScopeControl, "simulator", "{\"type\":\"object\",\"properties\":{}}"),
            Tool("tags_write", "Write located %M/%MW tags over Modbus TCP (Control scope; requires --allow-control).",
                ScopeControl, "tags",
                "{\"type\":\"object\",\"properties\":{\"address\":{\"type\":\"string\"},\"type\":{\"type\":\"string\"},\"value\":{},\"host\":{\"type\":\"string\"},\"port\":{\"type\":\"integer\"}},\"required\":[\"address\",\"value\"]}")
        };

        public static IReadOnlyList<McpToolSpec> All => Tools;

        public static List<McpToolSpec> Select(
            IList<string> scopes,
            IList<string> operations,
            bool allowControl)
        {
            var selected = new List<McpToolSpec>();
            foreach (McpToolSpec tool in Tools)
            {
                if (!HasScope(scopes, tool.MinScope))
                    continue;
                if (string.Equals(tool.MinScope, ScopeControl, StringComparison.OrdinalIgnoreCase)
                    && !allowControl)
                    continue;
                if (!string.IsNullOrEmpty(tool.Operation)
                    && operations != null && operations.Count > 0
                    && !ContainsIgnoreCase(operations, tool.Operation))
                    continue;
                selected.Add(tool);
            }
            return selected;
        }

        public static bool HasScope(IList<string> scopes, string required)
        {
            if (scopes == null || scopes.Count == 0)
                return false;
            if (ContainsIgnoreCase(scopes, ScopeControl))
                return true;
            if (string.Equals(required, ScopeControl, StringComparison.OrdinalIgnoreCase))
                return false;
            if (ContainsIgnoreCase(scopes, ScopeWrite))
                return true;
            if (string.Equals(required, ScopeWrite, StringComparison.OrdinalIgnoreCase))
                return false;
            return ContainsIgnoreCase(scopes, ScopeRead);
        }

        private static bool ContainsIgnoreCase(IList<string> list, string value)
        {
            if (list == null)
                return false;
            foreach (string item in list)
            {
                if (string.Equals(item, value, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static McpToolSpec Tool(
            string name, string description, string minScope, string operation, string schema) =>
            new McpToolSpec
            {
                Name = name,
                Description = description,
                MinScope = minScope,
                Operation = operation,
                InputSchemaJson = schema
            };
    }
}
