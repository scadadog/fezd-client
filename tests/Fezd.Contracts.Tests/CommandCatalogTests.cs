using System;
using System.Linq;
using Fezd.Contracts;
using Fezd.Contracts.Cli;
using Xunit;

namespace Fezd.Contracts.Tests
{
    public class CommandCatalogTests
    {
        [Fact]
        public void RemoteMode_HidesServerOnlyVerbs()
        {
            string[] localOnly =
            {
                "install", "register", "unregister", "disconnect", "inspect",
                "serve", "setup", "license", "pin"
            };
            foreach (string name in localOnly)
            {
                CommandInfo cmd = CommandCatalog.Find(name);
                Assert.NotNull(cmd);
                Assert.False(cmd.IsAvailableIn(remoteMode: true), name + " should be hidden from fezd-client");
                Assert.True(cmd.IsAvailableIn(remoteMode: false), name + " should appear on fezd-server");
                Assert.True(CommandCatalog.IsHostOnlyVerb(name));
            }

            // Removed from help; still host-only so fezd-client rejects it clearly.
            Assert.Null(CommandCatalog.Find("service"));
            Assert.True(CommandCatalog.IsHostOnlyVerb("service"));

            Assert.True(CommandCatalog.IsHostOnlyVerb("reg"));
            Assert.True(CommandCatalog.IsHostOnlyVerb("provision"));
            Assert.False(CommandCatalog.IsHostOnlyVerb("deploy"));
            Assert.False(CommandCatalog.IsHostOnlyVerb("health"));
            Assert.False(CommandCatalog.IsHostOnlyVerb("cancel"));
            Assert.False(CommandCatalog.IsHostOnlyVerb("mcp"));
            Assert.False(CommandCatalog.IsHostOnlyVerb("doctor"));
        }

        [Fact]
        public void Serve_DocumentsServiceControlFlags()
        {
            CommandInfo serve = CommandCatalog.Find("serve");
            Assert.NotNull(serve);
            string joined = string.Join(" ", serve.DetailLines);
            Assert.Contains("Windows service", joined);
            Assert.Contains(serve.Options, o => o.Spec == "--start");
            Assert.Contains(serve.Options, o => o.Spec == "--foreground");
            Assert.Contains(serve.Options, o => o.Spec == "--plain");
            Assert.Contains(serve.Options, o => o.Spec == "--restart");
        }

        [Fact]
        public void ClientSurface_IncludesRemoteOps()
        {
            foreach (string name in new[] { "health", "doctor", "build", "deploy", "export", "cancel", "mcp", "update" })
            {
                CommandInfo cmd = CommandCatalog.Find(name);
                Assert.NotNull(cmd);
                Assert.True(cmd.IsAvailableIn(remoteMode: true), name);
            }
        }

        [Fact]
        public void Update_IsAvailableOnBothSurfaces()
        {
            CommandInfo update = CommandCatalog.Find("update");
            Assert.NotNull(update);
            Assert.Equal(CommandAvailability.Both, update.Availability);
            Assert.True(update.IsAvailableIn(remoteMode: true));
            Assert.True(update.IsAvailableIn(remoteMode: false));
            Assert.Contains("fezd-client", string.Join(" ", update.DetailLinesFor(remoteMode: true)));
            Assert.Contains("PAT", string.Join(" ", update.DetailLinesFor(remoteMode: false)));
        }

        [Fact]
        public void Health_IsRemoteOnly_WithPingAlias()
        {
            CommandInfo health = CommandCatalog.Find("health");
            Assert.NotNull(health);
            Assert.Equal(CommandAvailability.Remote, health.Availability);
            Assert.True(health.IsAvailableIn(remoteMode: true));
            Assert.False(health.IsAvailableIn(remoteMode: false));
            Assert.Equal("health", CommandCatalog.Find("ping").Name);
            Assert.Equal("health", CommandCatalog.Find("remote").Name);
        }

        [Fact]
        public void Cancel_IsRemoteOnly()
        {
            CommandInfo cancel = CommandCatalog.Find("cancel");
            Assert.NotNull(cancel);
            Assert.Equal(CommandAvailability.Remote, cancel.Availability);
            Assert.True(cancel.IsAvailableIn(remoteMode: true));
            Assert.False(cancel.IsAvailableIn(remoteMode: false));
        }

        [Fact]
        public void Mcp_IsRemoteOnly_AndDocumentsAllowControl()
        {
            CommandInfo mcp = CommandCatalog.Find("mcp");
            Assert.NotNull(mcp);
            Assert.Equal(CommandAvailability.Remote, mcp.Availability);
            Assert.True(mcp.IsAvailableIn(remoteMode: true));
            Assert.False(mcp.IsAvailableIn(remoteMode: false));
            Assert.Contains(mcp.Options, o => o.Spec == "--allow-control");
            Assert.Contains("whoami", string.Join(" ", mcp.DetailLines));
        }

        [Fact]
        public void Help_ClientDoesNotAdvertiseServe()
        {
            var meta = new AppMetadata { Version = "9.9.9", Product = "FEZD" };
            string client = HelpRenderer.RenderUsage(meta, remoteMode: true);
            string server = HelpRenderer.RenderUsage(meta, remoteMode: false);

            Assert.Contains("fezd-client", client);
            Assert.Contains("fezd-client <command>", client);
            Assert.DoesNotContain("\n  serve", client);
            Assert.DoesNotContain("\n  provision", client);
            Assert.DoesNotContain("\n  service", client);
            Assert.DoesNotContain("\n  setup", client);
            Assert.DoesNotContain("\n  license", client);
            Assert.DoesNotContain("\n  install", client);
            Assert.DoesNotContain("\n  register", client);
            Assert.DoesNotContain("\n  unregister", client);
            Assert.DoesNotContain("\n  disconnect", client);
            Assert.DoesNotContain("\n  inspect", client);
            Assert.Contains("\n  doctor", client);
            Assert.Contains("\n  health", client);
            Assert.Contains("\n  mcp", client);
            Assert.Contains("\n  update", client);
            Assert.DoesNotContain("\n  mcp", server);
            Assert.Contains("\n  update", server);
            Assert.Contains("\n  serve", server);
            Assert.DoesNotContain("\n  service", server);
            Assert.Contains("--start", server);
            Assert.Contains("--foreground", server);

            Assert.Contains("fezd-server", server);
            Assert.Contains("\n  serve", server);
            Assert.Contains("\n  setup", server);
            Assert.Contains("\n  license", server);
            Assert.Contains("\n  disconnect", server);
            Assert.Contains("\n  inspect", server);
            Assert.Contains("\n  doctor", server);
            Assert.DoesNotContain("\n  provision", server);
            Assert.DoesNotContain("\n  cancel", server);
            Assert.DoesNotContain("\n  health", server);
        }

        [Fact]
        public void Help_ServerDoesNotListRemoteGlobalOptions()
        {
            var meta = new AppMetadata { Version = "9.9.9", Product = "FEZD" };
            string server = HelpRenderer.RenderUsage(meta, remoteMode: false);
            string client = HelpRenderer.RenderUsage(meta, remoteMode: true);

            Assert.DoesNotContain("--remote <url>", server);
            Assert.DoesNotContain("--connection <file>", server);
            Assert.DoesNotContain("--license <value>", server);
            Assert.DoesNotContain("--token <value>", server);
            Assert.DoesNotContain("--ca-cert <file>", server);
            Assert.DoesNotContain("--remote-timeout <sec>", server);

            Assert.Contains("--connection <file>", client);
            Assert.Contains("--remote <url>", client);
            Assert.Contains("--license <value>", client);
            Assert.Contains("--remote-timeout <sec>", client);
        }

        [Fact]
        public void Help_ClientDoesNotAdvertiseHostOnlyGlobalOptions()
        {
            var meta = new AppMetadata { Version = "9.9.9", Product = "FEZD" };
            string client = HelpRenderer.RenderUsage(meta, remoteMode: true);
            string server = HelpRenderer.RenderUsage(meta, remoteMode: false);

            string[] hostOnly =
            {
                "--config <path>",
                "--com-timeout <sec>",
                "--log-level <level>",
                "--json | --no-json",
            };
            foreach (string opt in hostOnly)
            {
                Assert.DoesNotContain(opt, client);
                Assert.Contains(opt, server);
            }

            // --verbose is available on both: server log-level shortcut + client debug log filter.
            Assert.Contains("--verbose, -v", client);
            Assert.Contains("--verbose, -v", server);
            Assert.Contains("--debug", client);
            Assert.Contains("--trace", client);
            Assert.Contains("--debug", server);
            Assert.Contains("--com-timeout <sec>", server);
        }

        [Fact]
        public void Help_ClientHidesLocalOnlyDeployMode()
        {
            var meta = new AppMetadata { Version = "9.9.9", Product = "FEZD" };
            string client = HelpRenderer.RenderUsage(meta, remoteMode: true);
            string server = HelpRenderer.RenderUsage(meta, remoteMode: false);

            Assert.DoesNotContain("--mode primary|secondary", client);
            Assert.Contains("--no-sim-restart", client);
            Assert.Contains("--mode primary|secondary", server);
            Assert.Contains("--build / --no-build", client);
            Assert.Contains("--app-password <pwd>", client);
            Assert.Contains(
                CommandCatalog.Find("deploy").Options,
                o => o.Summary != null && o.Summary.IndexOf("FEZD_APP_PASSWORD", StringComparison.Ordinal) >= 0);
            Assert.DoesNotContain("via the UDE broker", HelpRenderer.RenderPlatformsOffline());
            Assert.Contains("connected FEZD gateway", HelpRenderer.RenderPlatformsOffline());
            Assert.DoesNotContain("EcoStruxure", HelpRenderer.RenderPlatformsOffline());
            Assert.DoesNotContain("Modicon", HelpRenderer.RenderPlatformsOffline());
            Assert.Contains("deploy --simulator", HelpRenderer.RenderPlatformsOffline());
        }

        [Fact]
        public void Help_RendersOptionsFromCatalog()
        {
            CommandInfo deploy = CommandCatalog.Find("deploy");
            string[] clientDetails = HelpRenderer.ComposeDetailLines(deploy, remoteMode: true);
            string[] serverDetails = HelpRenderer.ComposeDetailLines(deploy, remoteMode: false);

            Assert.Contains(clientDetails, l => l.StartsWith("Options:", StringComparison.Ordinal));
            Assert.Contains(clientDetails, l => l.Contains("--app-password <pwd>"));
            Assert.DoesNotContain(clientDetails, l => l.Contains("--mode primary|secondary"));
            Assert.Contains(clientDetails, l => l.Contains("--no-sim-restart"));
            Assert.Contains(serverDetails, l => l.Contains("--mode primary|secondary"));
        }

        [Fact]
        public void Help_ClientExamplesPreferConnectionFile()
        {
            Assert.NotEmpty(CommandCatalog.ClientExamples);
            Assert.All(CommandCatalog.ClientExamples, ex =>
            {
                if (ex == "update")
                    return;
                Assert.Contains("--connection", ex);
            });
            Assert.Contains(CommandCatalog.ClientExamples, ex => ex == "update");
            Assert.DoesNotContain(CommandCatalog.ServerExamples, ex => ex.Contains("--remote"));
            Assert.Contains(CommandCatalog.ServerExamples, ex =>
                ex.StartsWith("setup --hostname", StringComparison.Ordinal));
            Assert.DoesNotContain(CommandCatalog.ServerExamples, ex => ex.Contains("0.0.0.0"));
            Assert.Contains(CommandCatalog.ClientExamples, ex =>
                ex.StartsWith("ping ", StringComparison.Ordinal));
            Assert.Contains(CommandCatalog.ClientExamples, ex =>
                ex.Contains("--simulator"));
            Assert.Contains(CommandCatalog.ClientExamples, ex =>
                ex.StartsWith("cancel ", StringComparison.Ordinal));
            Assert.Contains(CommandCatalog.ClientExamples, ex =>
                ex.StartsWith("mcp ", StringComparison.Ordinal));
            Assert.Contains(CommandCatalog.ClientExamples, ex =>
                ex.StartsWith("doctor ", StringComparison.Ordinal));
            Assert.Contains(CommandCatalog.ServerExamples, ex => ex == "update");
            Assert.Contains(CommandCatalog.ServerExamples, ex => ex == "serve");
            Assert.Contains(CommandCatalog.ServerExamples, ex => ex == "serve --status");
            Assert.DoesNotContain(CommandCatalog.ServerExamples, ex =>
                ex.StartsWith("service ", StringComparison.Ordinal));
        }

        [Fact]
        public void Help_IncludesScadadogAttributionAndAboutPointer()
        {
            var meta = new AppMetadata { Version = "9.9.9", Product = "FEZD" };
            string client = HelpRenderer.RenderUsage(meta, remoteMode: true);
            string about = HelpRenderer.RenderAbout(meta, remoteMode: true);

            Assert.Contains("SCADADOG LLC", client);
            Assert.Contains("https://www.scadadog.com", client);
            Assert.Contains("info@scadadog.com", client);
            Assert.Contains("fezd-client about", client);
            Assert.Contains("SCADADOG LLC", about);
            Assert.Contains("https://www.scadadog.com", about);
            Assert.Contains("info@scadadog.com", about);
            Assert.Contains("Licensing", about);
            Assert.Contains("2024", about);
            Assert.Contains("connection file", about);
            Assert.Contains("version control", about);
            Assert.Contains("own risk", about);
            Assert.Contains("PLC Simulator for Copia Actions", about);
            Assert.Contains(".zef", about);
            Assert.DoesNotContain("Schneider Electric", about);
            Assert.DoesNotContain("Control Expert", about);
            Assert.DoesNotContain("EcoStruxure", about);
            Assert.DoesNotContain("EcoStruxure", client);
            Assert.Contains("PLC Simulator for Copia Actions", client);
            Assert.Contains("Upload a .zef to the FEZD gateway", client);
            Assert.Contains("--simulator", client);
        }

        [Fact]
        public void RenderProfile_ShowsVendorToolchainAndSimulatorFamilies()
        {
            var profile = new AutomationProfileDto
            {
                Id = "schneider-control-expert",
                Vendor = "Schneider Electric",
                Toolchain = "EcoStruxure Control Expert",
                DisplayName = "Control Expert gateway",
                Platforms =
                {
                    new AutomationPlatformDto
                    {
                        Family = "Modicon M340",
                        Prefixes = "BMX P34",
                        Simulator = true,
                        Physical = true
                    },
                    new AutomationPlatformDto
                    {
                        Family = "Modicon M580 (ePAC)",
                        Prefixes = "BME P58",
                        Simulator = true,
                        Physical = true
                    }
                },
                Simulator = new SimulatorProfileDto
                {
                    DisplayName = "Control Expert PLC Simulator",
                    Families = { "M340", "M580" }
                },
                Note = "Test note."
            };

            string text = HelpRenderer.RenderProfile(profile);
            Assert.Contains("Schneider Electric", text);
            Assert.Contains("EcoStruxure Control Expert", text);
            Assert.Contains("Modicon M340", text);
            Assert.Contains("Modicon M580", text);
            Assert.Contains("M340", text);
            Assert.Contains("M580", text);
            Assert.Contains("simulator", text);
        }

        [Fact]
        public void Find_ResolvesAliases()
        {
            Assert.Equal("health", CommandCatalog.Find("ping").Name);
            Assert.Equal("health", CommandCatalog.Find("remote").Name);
            Assert.Equal("platforms", CommandCatalog.Find("plcs").Name);
        }

        [Fact]
        public void HostOnlyVerb_CoversEveryLocalOnlyCatalogEntry()
        {
            foreach (CommandInfo cmd in CommandCatalog.Commands.Where(c =>
                c.Availability == CommandAvailability.LocalOnly))
            {
                Assert.True(CommandCatalog.IsHostOnlyVerb(cmd.Name), cmd.Name);
                foreach (string alias in cmd.Aliases)
                    Assert.True(CommandCatalog.IsHostOnlyVerb(alias), alias);
            }
        }
    }
}
