using System.Collections.Generic;
using System.Linq;
using Fezd.Client.Mcp;
using Xunit;

namespace Fezd.Client.Tests
{
    public class McpToolCatalogTests
    {
        [Fact]
        public void Select_ReadScope_OmitsWriteAndControl()
        {
            List<McpToolSpec> tools = McpToolCatalog.Select(
                new[] { "read" },
                new[] { "doctor", "build", "export", "deploy", "simulator", "tags" },
                allowControl: true);

            Assert.Contains(tools, t => t.Name == "whoami");
            Assert.Contains(tools, t => t.Name == "doctor");
            Assert.Contains(tools, t => t.Name == "tags_read");
            Assert.DoesNotContain(tools, t => t.Name == "build");
            Assert.DoesNotContain(tools, t => t.Name == "deploy");
            Assert.DoesNotContain(tools, t => t.Name == "tags_write");
        }

        [Fact]
        public void Select_WriteScope_IncludesBuild_OmitsControlWithoutFlag()
        {
            List<McpToolSpec> tools = McpToolCatalog.Select(
                new[] { "write" },
                new[] { "doctor", "build", "export", "deploy", "simulator", "tags" },
                allowControl: false);

            Assert.Contains(tools, t => t.Name == "build");
            Assert.Contains(tools, t => t.Name == "export");
            Assert.DoesNotContain(tools, t => t.Name == "deploy");
            Assert.DoesNotContain(tools, t => t.Name == "simulator_stop");
            Assert.DoesNotContain(tools, t => t.Name == "tags_write");
            Assert.DoesNotContain(tools, t => t.Name == "cancel");
        }

        [Fact]
        public void Select_ControlTools_RequireAllowControlEvenWithControlScope()
        {
            List<McpToolSpec> without = McpToolCatalog.Select(
                new[] { "control" },
                new[] { "deploy", "simulator", "tags" },
                allowControl: false);
            List<McpToolSpec> with = McpToolCatalog.Select(
                new[] { "control" },
                new[] { "deploy", "simulator", "tags" },
                allowControl: true);

            Assert.DoesNotContain(without, t => t.Name == "deploy");
            Assert.Contains(with, t => t.Name == "deploy");
            Assert.Contains(with, t => t.Name == "tags_write");
            Assert.Contains(with, t => t.Name == "simulator_stop");
        }

        [Fact]
        public void Select_IntersectsProfileOperations()
        {
            List<McpToolSpec> tools = McpToolCatalog.Select(
                new[] { "control" },
                new[] { "doctor" },
                allowControl: true);

            Assert.Contains(tools, t => t.Name == "whoami");
            Assert.Contains(tools, t => t.Name == "profile");
            Assert.Contains(tools, t => t.Name == "doctor");
            Assert.DoesNotContain(tools, t => t.Name == "build");
            Assert.DoesNotContain(tools, t => t.Name == "deploy");
        }

        [Fact]
        public void Select_EmptyScopes_YieldsNoTools()
        {
            List<McpToolSpec> tools = McpToolCatalog.Select(
                new string[0],
                new[] { "doctor", "build" },
                allowControl: true);
            Assert.Empty(tools);
        }

        [Fact]
        public void Handle_InitializeAndList_DoNotRequireExecutor()
        {
            List<McpToolSpec> tools = McpToolCatalog.Select(
                new[] { "read" }, new[] { "doctor", "simulator" }, allowControl: false);

            string init = McpStdioServer.Handle(
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{}}",
                tools, exec: null, version: "9.9.9");
            Assert.Contains("\"protocolVersion\":\"2024-11-05\"", init);
            Assert.Contains("fezd-client", init);
            Assert.Contains("/mcp", init);

            string list = McpStdioServer.Handle(
                "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}",
                tools, exec: null, version: "9.9.9");
            Assert.Contains("\"name\":\"whoami\"", list);
            Assert.Contains("\"name\":\"doctor\"", list);
            Assert.DoesNotContain("\"name\":\"deploy\"", list);
        }

        [Fact]
        public void Handle_UnknownOrUnauthorizedTool_IsJsonRpcError()
        {
            List<McpToolSpec> tools = McpToolCatalog.Select(
                new[] { "read" }, new[] { "doctor" }, allowControl: false);

            string reply = McpStdioServer.Handle(
                "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"deploy\",\"arguments\":{}}}",
                tools, exec: null, version: "1.0.0");
            Assert.Contains("\"code\":-32601", reply);
            Assert.Contains("unauthorized", reply.ToLowerInvariant());
        }

        [Fact]
        public void AllControlTools_AreGatedByAllowControl()
        {
            string[] control = McpToolCatalog.All
                .Where(t => t.MinScope == McpToolCatalog.ScopeControl)
                .Select(t => t.Name)
                .ToArray();
            Assert.Contains("deploy", control);
            Assert.Contains("cancel", control);
            Assert.Contains("tags_write", control);
            Assert.Contains("simulator_stop", control);
        }
    }
}
