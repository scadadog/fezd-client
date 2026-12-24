using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Fezd.Contracts;

namespace Fezd.Client.Mcp
{
    /// <summary>
    /// Stdio JSON-RPC MCP server. License is verified with <c>whoami</c> before
    /// any tools are listed. Does not expose a gateway <c>/mcp</c> URL.
    /// </summary>
    public static class McpStdioServer
    {
        public const string ProtocolVersion = "2024-11-05";

        public static int Run(
            RemoteFezdExecutor exec,
            bool allowControl,
            string version,
            TextReader input,
            TextWriter output,
            TextWriter error)
        {
            RemoteCheckResult check = exec.Check();
            if (!check.Ok)
            {
                error.WriteLine("ERROR: FEZD license/connection check failed: " +
                                (check.Detail ?? "gateway whoami was not authorized."));
                return FezdExitCodes.ConnectivityError;
            }

            List<McpToolSpec> tools = McpToolCatalog.Select(
                check.Scopes,
                check.Profile != null ? check.Profile.Operations : null,
                allowControl);

            error.WriteLine("[INFO] fezd-client mcp licensed scopes=" +
                            string.Join(",", check.Scopes ?? new List<string>()) +
                            " tools=" + tools.Count +
                            (allowControl ? " allow-control" : ""));

            string line;
            while ((line = ReadMessage(input)) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                string reply = Handle(line, tools, exec, version);
                if (reply != null)
                    WriteMessage(output, reply);
            }

            return FezdExitCodes.Ok;
        }

        public static string Handle(
            string json,
            List<McpToolSpec> tools,
            RemoteFezdExecutor exec,
            string version)
        {
            using (JsonDocument doc = JsonDocument.Parse(json))
            {
                JsonElement root = doc.RootElement;
                string method = root.TryGetProperty("method", out JsonElement m)
                    ? m.GetString()
                    : null;
                bool hasId = root.TryGetProperty("id", out JsonElement idEl)
                             && idEl.ValueKind != JsonValueKind.Null
                             && idEl.ValueKind != JsonValueKind.Undefined;
                string idJson = hasId ? idEl.GetRawText() : null;

                if (string.IsNullOrEmpty(method))
                    return hasId ? Error(idJson, -32600, "Missing method") : null;

                if (!hasId)
                    return null;

                try
                {
                    if (method == "initialize")
                        return Result(idJson, InitializePayload(version));
                    if (method == "ping")
                        return Result(idJson, "{}");
                    if (method == "tools/list")
                        return Result(idJson, ToolsPayload(tools));
                    if (method == "tools/call")
                    {
                        JsonElement args = default;
                        string name = null;
                        if (root.TryGetProperty("params", out JsonElement p))
                        {
                            if (p.TryGetProperty("name", out JsonElement n))
                                name = n.GetString();
                            if (p.TryGetProperty("arguments", out JsonElement a))
                                args = a;
                        }
                        if (!ContainsTool(tools, name))
                            return Error(idJson, -32601, "Unknown or unauthorized tool '" + name + "'.");
                        string text = McpToolDispatcher.Invoke(exec, name, args);
                        return Result(idJson, CallPayload(text, isError: false));
                    }
                    if (method == "shutdown")
                        return Result(idJson, "{}");
                    return Error(idJson, -32601, "Method not found: " + method);
                }
                catch (RemoteCommsException ex)
                {
                    return Result(idJson, CallPayload(ex.Message, isError: true));
                }
                catch (Exception ex)
                {
                    return Error(idJson, -32603, ex.Message);
                }
            }
        }

        private static bool ContainsTool(List<McpToolSpec> tools, string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;
            foreach (McpToolSpec t in tools)
            {
                if (string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static string InitializePayload(string version)
        {
            return "{\"protocolVersion\":\"" + ProtocolVersion + "\"," +
                   "\"capabilities\":{\"tools\":{}}," +
                   "\"serverInfo\":{\"name\":\"fezd-client\",\"version\":" + JsonString(version ?? "0.0.0") + "}," +
                   "\"instructions\":\"FEZD MCP is a licensed client adapter. It talks REST to the gateway; do not point agents at https://host/mcp. Control tools (deploy, tags_write, simulator_stop) require --allow-control.\"}";
        }

        private static string ToolsPayload(List<McpToolSpec> tools)
        {
            var sb = new StringBuilder();
            sb.Append("{\"tools\":[");
            for (int i = 0; i < tools.Count; i++)
            {
                if (i > 0) sb.Append(',');
                McpToolSpec t = tools[i];
                sb.Append("{\"name\":").Append(JsonString(t.Name));
                sb.Append(",\"description\":").Append(JsonString(t.Description));
                sb.Append(",\"inputSchema\":").Append(t.InputSchemaJson ?? "{}");
                sb.Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private static string CallPayload(string text, bool isError)
        {
            return "{\"content\":[{\"type\":\"text\",\"text\":" +
                   JsonString(text) + "}],\"isError\":" +
                   (isError ? "true" : "false") + "}";
        }

        private static string Result(string idJson, string resultJson) =>
            "{\"jsonrpc\":\"2.0\",\"id\":" + idJson + ",\"result\":" + resultJson + "}";

        private static string Error(string idJson, int code, string message) =>
            "{\"jsonrpc\":\"2.0\",\"id\":" + idJson +
            ",\"error\":{\"code\":" + code + ",\"message\":" + JsonString(message) + "}}";

        private static string JsonString(string value) =>
            "\"" + JsonEncodedText.Encode(value ?? "").ToString() + "\"";

        private static string ReadMessage(TextReader input)
        {
            string first = input.ReadLine();
            if (first == null)
                return null;
            if (!first.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                return first;

            int len = 0;
            int.TryParse(first.Substring("Content-Length:".Length).Trim(), out len);
            string header;
            while ((header = input.ReadLine()) != null && header.Length > 0)
            { /* skip remaining headers */ }

            if (len <= 0)
                return "{}";
            char[] buf = new char[len];
            int read = 0;
            while (read < len)
            {
                int n = input.Read(buf, read, len - read);
                if (n <= 0)
                    break;
                read += n;
            }
            return new string(buf, 0, read);
        }

        private static void WriteMessage(TextWriter output, string json)
        {
            int byteLen = Encoding.UTF8.GetByteCount(json ?? "");
            output.Write("Content-Length: ");
            output.Write(byteLen.ToString());
            output.Write("\r\n\r\n");
            output.Write(json);
            output.Flush();
        }
    }
}
