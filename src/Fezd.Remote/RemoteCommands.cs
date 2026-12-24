using System;
using System.IO;
using Fezd.Client;
using Fezd.Client.Mcp;
using Fezd.Contracts;
using Fezd.Contracts.Cli;

namespace Fezd.Remote
{
    /// <summary>
    /// Remote-mode verb handlers. Each builds a request DTO from the parsed
    /// command line and runs it through <see cref="RemoteFezdExecutor"/> against the
    /// gateway named by <c>--connection</c> / <c>--remote</c> / <c>FEZD_URL</c>.
    /// </summary>
    internal static class RemoteCommands
    {
        public static int Health(CommandLine cl)
        {
            using (var exec = new RemoteFezdExecutor(BuildOptions(cl)))
            {
                RemoteCheckResult r = exec.Check();
                Console.WriteLine();
                Console.WriteLine($"  Gateway health: {r.Endpoint}");
                Console.WriteLine("  " + new string('-', 50));
                Console.WriteLine($"         HTTP route : {r.Route}");
                Line(r.UsesProxy ? "Proxy TCP connect" : "Gateway TCP connect", r.TcpOk);
                Line("TLS trust", r.TlsOk);
                Line("Bearer auth (whoami)", r.AuthOk);
                if (!string.IsNullOrEmpty(r.ServerVersion))
                    Console.WriteLine($"         server version : {r.ServerVersion}");
                if (r.Profile != null)
                {
                    if (!string.IsNullOrEmpty(r.Profile.Vendor) || !string.IsNullOrEmpty(r.Profile.Toolchain))
                        Console.WriteLine($"         automation     : {r.Profile.Vendor} / {r.Profile.Toolchain}");
                    if (r.Profile.Simulator != null && r.Profile.Simulator.Families != null &&
                        r.Profile.Simulator.Families.Count > 0)
                    {
                        Console.WriteLine("         simulator      : " +
                                          (r.Profile.Simulator.DisplayName ?? "PLC Simulator") +
                                          " (" + string.Join(", ", r.Profile.Simulator.Families) + ")");
                    }
                }
                if (r.Scopes != null && r.Scopes.Count > 0)
                    Console.WriteLine($"         granted scopes : {string.Join(", ", r.Scopes)}");
                Console.WriteLine();

                if (r.Ok)
                {
                    Console.WriteLine("Gateway reachable and authorized.");
                    return FezdExitCodes.Ok;
                }
                Console.Error.WriteLine("ERROR: " + (r.Detail ?? "Gateway health check failed."));
                return FezdExitCodes.ConnectivityError;
            }
        }

        public static int Platforms(CommandLine cl)
        {
            if (!HasRemoteTarget(cl))
            {
                Console.WriteLine(HelpRenderer.RenderPlatformsOffline());
                return FezdExitCodes.Ok;
            }

            using (var exec = new RemoteFezdExecutor(BuildOptions(cl)))
            {
                AutomationProfileDto profile = exec.GetProfile();
                Console.WriteLine(HelpRenderer.RenderProfile(profile));
                return FezdExitCodes.Ok;
            }
        }

        public static int Doctor(CommandLine cl)
        {
            RemoteCliGuards.EnsureDoctorFlagsSupported(cl);

            var options = new DoctorOptionsDto
            {
                Simulator = cl.HasFlag("simulator", "sim"),
                TargetAddress = cl.GetOption(new[] { "target", "address" }),
                Port = cl.GetInt("port", 502),
                ConnectTimeoutMs = cl.GetInt("timeout", 3000),
                TestProjectPath = cl.GetOption(new[] { "test-project", "test-zef", "test" }),
                Deep = cl.HasFlag("deep")
            };

            using (var exec = new RemoteFezdExecutor(BuildOptions(cl)))
            {
                DoctorReportDto report = exec.Doctor(options);
                PrintDoctorReport(report);
                if (!report.Healthy)
                {
                    Console.Error.WriteLine(
                        "ERROR: Doctor found " + report.FailCount + " blocking issue(s).");
                    return FezdExitCodes.DoctorFailed;
                }
                Console.WriteLine(report.WarnCount > 0
                    ? "Environment usable with " + report.WarnCount + " warning(s)."
                    : "Environment healthy. All checks passed.");
                return FezdExitCodes.Ok;
            }
        }

        public static int Build(CommandLine cl)
        {
            string zef = RequireZef(cl);
            bool saveStu = cl.HasFlag("stu", "save-stu");
            string outDir = cl.GetOption(new[] { "out", "output" });
            string stuPath = saveStu
                ? Path.Combine(string.IsNullOrEmpty(outDir) ? Directory.GetCurrentDirectory() : outDir,
                    Path.GetFileNameWithoutExtension(zef) + ".stu")
                : null;

            using (var exec = new RemoteFezdExecutor(BuildOptions(cl)))
                return Finish(exec.Build(new BuildRequestDto
                {
                    ZefPath = zef,
                    OutputStuPath = stuPath,
                    SaveStu = saveStu,
                    AppPassword = AppPassword(cl),
                    AppPasswordOld = cl.GetOption("app-password-old", string.Empty)
                }));
        }

        public static int Deploy(CommandLine cl)
        {
            RemoteCliGuards.EnsureDeployFlagsSupported(cl);

            string zef = RequireZef(cl);
            bool simulator = cl.HasFlag("simulator", "sim");
            string targetAddress = cl.GetOption(new[] { "target", "address" });
            if (simulator && string.IsNullOrWhiteSpace(targetAddress))
                targetAddress = "127.0.0.1";
            var req = new DeployRequestDto
            {
                ZefPath = zef,
                TargetAddress = targetAddress,
                Port = cl.GetInt("port", 502),
                Driver = cl.GetOption("driver", "TCPIP"),
                Target = simulator ? TargetKindDto.Simulator : TargetKindDto.Plc,
                BuildBeforeDeploy = cl.GetSwitch("build") ?? true,
                Download = true,
                Run = cl.GetSwitch("run") ?? false,
                Force = cl.HasFlag("force", "f"),
                AppPassword = AppPassword(cl),
                AppPasswordOld = cl.GetOption("app-password-old", string.Empty),
                OutputDir = cl.GetOption(new[] { "out", "output" }),
                SaveStu = cl.GetSwitch("save-stu") ?? cl.HasFlag("stu"),
                SaveSta = cl.GetSwitch("save-sta") ?? cl.HasFlag("sta"),
                RestartSimulator = !cl.HasFlag("no-sim-restart")
            };

            RemoteOptions opts = BuildOptions(cl);
            Console.WriteLine($"Deploying {zef} to {(simulator ? "SIMULATOR" : req.TargetAddress)} " +
                              $"(driver={req.Driver})...");
            using (var exec = new RemoteFezdExecutor(opts))
                return Finish(exec.Deploy(req));
        }

        public static int Export(CommandLine cl)
        {
            string zef = RequireZef(cl);
            bool saveStu = cl.HasFlag("stu", "save-stu");
            bool saveSta = cl.HasFlag("sta", "save-sta");
            if (!saveStu && !saveSta)
            {
                Console.Error.WriteLine("ERROR: Nothing to export. Specify --stu and/or --sta.");
                return FezdExitCodes.UsageError;
            }
            var req = new ExportRequestDto
            {
                ZefPath = zef,
                OutputDir = cl.GetOption(new[] { "out", "output" }),
                SaveStu = saveStu,
                SaveSta = saveSta,
                Build = cl.GetSwitch("build") ?? true,
                AppPassword = AppPassword(cl),
                AppPasswordOld = cl.GetOption("app-password-old", string.Empty)
            };
            using (var exec = new RemoteFezdExecutor(BuildOptions(cl)))
                return Finish(exec.Export(req));
        }

        public static int Cancel(CommandLine cl)
        {
            if (cl.Positionals.Count < 2 || string.IsNullOrWhiteSpace(cl.Positionals[1]))
                throw new RemoteCommsException(
                    "Missing session id. Usage: fezd-client cancel <session-id> --connection <file>.",
                    FezdExitCodes.UsageError);

            string sessionId = cl.Positionals[1].Trim();
            using (var exec = new RemoteFezdExecutor(BuildOptions(cl)))
            {
                SessionStatusDto status = exec.CancelSession(sessionId);
                Console.WriteLine($"Session {status.Id} cancel requested (phase={status.Phase}).");
                return FezdExitCodes.Ok;
            }
        }

        /// <summary>
        /// Stdio MCP for agents. Stamps <c>X-Fezd-Client: mcp</c> and refuses to
        /// list tools until <see cref="RemoteFezdExecutor.Check"/> succeeds.
        /// </summary>
        public static int Mcp(CommandLine cl, string version)
        {
            RemoteOptions opts = BuildOptions(cl);
            opts.ClientName = "mcp";
            using (var exec = new RemoteFezdExecutor(opts))
                return McpStdioServer.Run(
                    exec,
                    cl.HasFlag("allow-control"),
                    version,
                    Console.In,
                    Console.Out,
                    Console.Error);
        }

        public static int Sim(CommandLine cl)
        {
            string sub = cl.Positionals.Count > 1
                ? cl.Positionals[1].Trim().ToLowerInvariant()
                : "status";

            using (var exec = new RemoteFezdExecutor(BuildOptions(cl)))
            {
                switch (sub)
                {
                    case "status":
                    {
                        SimulatorStatusDto s = exec.SimulatorStatus();
                        Console.WriteLine();
                        Console.WriteLine("  PLC Simulator (gateway host)");
                        Console.WriteLine("  " + new string('-', 40));
                        Console.WriteLine("  managed        : " + s.Managed);
                        Console.WriteLine("  exePath        : " + (s.ExePath ?? s.ResolveError ?? "(unknown)"));
                        Console.WriteLine("  running        : " + s.Running +
                                          (s.Pid.HasValue ? " (PID " + s.Pid.Value + ")" : ""));
                        Console.WriteLine("  port           : " + s.Port);
                        Console.WriteLine("  portListening  : " + s.PortListening);
                        Console.WriteLine("  startedByFezd  : " + s.StartedByFezd);
                        Console.WriteLine();
                        return FezdExitCodes.Ok;
                    }
                    case "stop":
                    {
                        SimulatorStopResultDto r = exec.SimulatorStop();
                        Console.WriteLine(r.Message ?? (r.Stopped ? "Simulator stopped." : "Simulator was not running."));
                        return FezdExitCodes.Ok;
                    }
                    case "start":
                        throw new RemoteCommsException(
                            "sim start is local-only (fezd-server sim start). " +
                            "Remote deploys with --simulator auto-start the simulator on the gateway.",
                            FezdExitCodes.UsageError);
                    default:
                        throw new RemoteCommsException(
                            "Unknown sim subcommand '" + sub + "'. Use: sim stop|status",
                            FezdExitCodes.UsageError);
                }
            }
        }

        // ---- helpers ----

        private static int Finish(JobResultDto result)
        {
            if (!result.Success && !string.IsNullOrEmpty(result.Message))
            {
                if (result.ExitCode == FezdExitCodes.BuildError)
                {
                    Console.Error.WriteLine();
                    Console.Error.WriteLine(
                        "CRITICAL: PROJECT BUILD FAILED — Control Expert reported errors in the " +
                        "PLC/project code being deployed. This is not an FEZD automation or " +
                        "gateway fault; open the project in Control Expert, fix the build " +
                        "errors, and redeploy.");
                    // Print every line of the server-supplied report (includes CE Output Window).
                    foreach (string line in result.Message.Replace("\r\n", "\n").Split('\n'))
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                            Console.Error.WriteLine("FATAL: " + line.TrimEnd());
                    }
                    if (result.Message.IndexOf("app-password", StringComparison.OrdinalIgnoreCase) < 0 &&
                        result.Message.IndexOf("Protected Engineering Link", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        Console.Error.WriteLine(
                            "HINT: If this project needs an application password, re-run with " +
                            "--app-password <pwd> (or set FEZD_APP_PASSWORD).");
                    }
                    if (result.Artifacts != null)
                    {
                        foreach (string name in result.Artifacts)
                        {
                            if (string.Equals(name, "build-errors.txt", StringComparison.OrdinalIgnoreCase))
                                Console.Error.WriteLine("HINT: Full build report also saved as artifact: " + name);
                        }
                    }
                }
                else
                {
                    Console.Error.WriteLine("ERROR: " + result.Message);
                }
            }
            return result.ExitCode;
        }

        internal static RemoteOptions BuildOptions(CommandLine cl) => RequireRemote(cl);

        /// <summary>
        /// True when the user supplied a gateway URL (connection file, FEZD_URL, or --remote).
        /// Used by <c>platforms</c> so a bare invocation prints the offline note instead of
        /// failing with "missing gateway URL".
        /// </summary>
        internal static bool HasRemoteTarget(CommandLine cl)
        {
            if (cl == null) return false;
            if (!string.IsNullOrEmpty(cl.GetOption("remote"))) return true;
            if (!string.IsNullOrEmpty(cl.GetOption("connection"))) return true;
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FEZD_URL"))) return true;
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FEZD_CONNECTION"))) return true;
            return !string.IsNullOrEmpty(InferConnectionPath(cl));
        }

        /// <summary>
        /// Resolve remote options: connection file / FEZD_CONNECTION first, then env,
        /// then CLI flags. Non-loopback hosts require HTTPS. Pin / --ca-cert are
        /// optional: omit them to trust the system CA store (public Let's Encrypt,
        /// corp TLS-inspection proxies). Keep FEZD_PIN only when pinning a known leaf
        /// (e.g. self-signed direct path); pinning breaks under TLS inspection.
        /// </summary>
        internal static RemoteOptions RequireRemote(CommandLine cl)
        {
            string url = null;
            string token = null;
            string pin = null;
            string connectionPathUsed = null;

            if (cl.HasFlag("connection") && string.IsNullOrEmpty(cl.GetOption("connection")))
            {
                throw new RemoteCommsException(
                    "Missing path for --connection. Example: fezd-client ping --connection ./client.fezd.env",
                    FezdExitCodes.UsageError);
            }

            string connectionPath = cl.GetOption("connection")
                ?? Environment.GetEnvironmentVariable("FEZD_CONNECTION")
                ?? InferConnectionPath(cl);
            if (!string.IsNullOrWhiteSpace(connectionPath))
            {
                connectionPathUsed = connectionPath;
                ConnectionFile conn = ConnectionFile.Parse(connectionPath);
                if (!string.IsNullOrEmpty(conn.Url))
                    url = conn.Url;
                if (!string.IsNullOrEmpty(conn.Token))
                    token = conn.Token;
                if (!string.IsNullOrEmpty(conn.PinSha256))
                    pin = conn.PinSha256;
            }

            string envUrl = Environment.GetEnvironmentVariable("FEZD_URL");
            if (!string.IsNullOrWhiteSpace(envUrl))
                url = envUrl;
            string envToken = Environment.GetEnvironmentVariable("FEZD_TOKEN")
                ?? Environment.GetEnvironmentVariable("FEZD_LICENSE");
            if (!string.IsNullOrWhiteSpace(envToken))
                token = envToken;
            string envPin = Environment.GetEnvironmentVariable("FEZD_PIN");
            if (!string.IsNullOrWhiteSpace(envPin))
                pin = envPin;

            string remoteFlag = cl.GetOption("remote");
            if (!string.IsNullOrEmpty(remoteFlag))
                url = remoteFlag;
            string tokenFlag = cl.GetOption("token") ?? cl.GetOption("license");
            if (!string.IsNullOrEmpty(tokenFlag))
                token = tokenFlag;
            string pinFlag = cl.GetOption("pin");
            if (!string.IsNullOrEmpty(pinFlag))
                pin = pinFlag;
            string caCert = cl.GetOption(new[] { "ca-cert", "cacert" });

            if (string.IsNullOrEmpty(url))
            {
                if (!string.IsNullOrEmpty(connectionPathUsed))
                {
                    throw new RemoteCommsException(
                        "Connection file '" + connectionPathUsed + "' has no FEZD_URL=... line. " +
                        "Expected FEZD_URL=https://fezd.scadadog.com (and FEZD_TOKEN=...).",
                        FezdExitCodes.UsageError);
                }
                throw new RemoteCommsException(
                    "Missing gateway URL. Pass --connection <file>, --remote <https url>, or set FEZD_URL. " +
                    "Example: fezd-client ping --connection ./client.fezd.env",
                    FezdExitCodes.UsageError);
            }
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri baseUrl) ||
                (baseUrl.Scheme != Uri.UriSchemeHttps && baseUrl.Scheme != Uri.UriSchemeHttp))
                throw new RemoteCommsException($"Invalid gateway URL: '{url}'.", FezdExitCodes.UsageError);

            RemoteCliGuards.EnsureSecureTransport(baseUrl);

            if (!string.IsNullOrEmpty(pin))
            {
                Emit("warn",
                    "FEZD_PIN/--pin is deprecated legacy TLS pinning. Prefer system CA trust " +
                    "(public Let's Encrypt or corp proxy root) with FEZD_TOKEN only. " +
                    "Pinning breaks under TLS inspection.");
            }

            return new RemoteOptions
            {
                BaseUrl = baseUrl,
                Token = token,
                PinSha256 = pin,
                CaCertPath = caCert,
                TimeoutSeconds = cl.GetInt("remote-timeout", 300),
                UploadChunkKb = cl.GetInt("upload-chunk-kb", 0),
                NoChunkedUpload = cl.HasFlag("no-chunked-upload"),
                TraceHttp = cl.HasFlag("debug") || cl.HasFlag("trace"),
                Verbose = cl.HasFlag("verbose", "v") || cl.HasFlag("debug") || cl.HasFlag("trace"),
                NoProxy = cl.HasFlag("no-proxy"),
                Emit = (level, msg) => Emit(level, msg)
            };
        }

        /// <summary>
        /// Accept <c>fezd-client ping ./client.fezd.env</c> (path as positional) in addition
        /// to <c>--connection</c>, which is a common mistake from the license-file comment.
        /// </summary>
        private static string InferConnectionPath(CommandLine cl)
        {
            for (int i = 1; i < cl.Positionals.Count; i++)
            {
                string candidate = cl.Positionals[i];
                if (ConnectionFile.LooksLikeConnectionPath(candidate))
                    return candidate.Trim().Trim('"').Trim('\'');
            }
            return null;
        }

        private static void Emit(string level, string message)
        {
            string tag = (level ?? "info").ToUpperInvariant();
            if (string.Equals(level, "error", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(level, "fatal", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(level, "warn", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(level, "warning", StringComparison.OrdinalIgnoreCase))
                Console.Error.WriteLine($"[{tag}] {message}");
            else
                Console.WriteLine($"[{tag}] {message}");
        }

        private static string AppPassword(CommandLine cl) =>
            cl.GetOption("app-password") ?? Environment.GetEnvironmentVariable("FEZD_APP_PASSWORD");

        private static string RequireZef(CommandLine cl)
        {
            if (cl.Positionals.Count < 2)
                throw new RemoteCommsException(
                    "Missing project file. Usage: fezd-client <command> <zef-file> --connection <file> [options].",
                    FezdExitCodes.UsageError);
            return cl.Positionals[1];
        }

        private static void Line(string label, bool ok) =>
            Console.WriteLine($"  [ {(ok ? "OK " : "FAIL")} ] {label}");

        private static void PrintDoctorReport(DoctorReportDto report)
        {
            Console.WriteLine();
            Console.WriteLine("  FEZD DOCTOR REPORT");
            Console.WriteLine("  " + new string('-', 60));

            foreach (CheckResultDto r in report.Results)
            {
                WriteDoctorStatus(r.Status);
                Console.WriteLine("  " + r.Name);
                Console.WriteLine("        " + r.Detail);
                if (!string.IsNullOrWhiteSpace(r.Remedy) &&
                    (r.Status == CheckStatusDto.Fail || r.Status == CheckStatusDto.Warn))
                {
                    Console.WriteLine("        -> " + r.Remedy);
                }
            }

            Console.WriteLine("  " + new string('-', 60));
            Console.WriteLine(
                "  PASS " + report.PassCount + "   WARN " + report.WarnCount + "   " +
                "FAIL " + report.FailCount + "   SKIP " + report.SkipCount);
            Console.WriteLine();
        }

        private static void WriteDoctorStatus(CheckStatusDto status)
        {
            ConsoleColor original = Console.ForegroundColor;
            string tag;
            switch (status)
            {
                case CheckStatusDto.Pass:
                    Console.ForegroundColor = ConsoleColor.Green;
                    tag = "[PASS]";
                    break;
                case CheckStatusDto.Warn:
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    tag = "[WARN]";
                    break;
                case CheckStatusDto.Fail:
                    Console.ForegroundColor = ConsoleColor.Red;
                    tag = "[FAIL]";
                    break;
                default:
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    tag = "[SKIP]";
                    break;
            }
            Console.Write("  " + tag);
            Console.ForegroundColor = original;
        }
    }
}
