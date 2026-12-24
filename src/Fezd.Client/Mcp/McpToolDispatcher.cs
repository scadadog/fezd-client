using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Fezd.Contracts;

namespace Fezd.Client.Mcp
{
    internal static class McpToolDispatcher
    {
        public static string Invoke(RemoteFezdExecutor exec, string name, JsonElement args)
        {
            switch ((name ?? "").Trim().ToLowerInvariant())
            {
                case "whoami":
                {
                    RemoteCheckResult check = exec.Check();
                    return JsonSerializer.Serialize(
                        new WhoAmIDto { TokenId = check.TokenId, Scopes = check.Scopes },
                        FezdJsonContext.Default.WhoAmIDto);
                }
                case "profile":
                    return JsonSerializer.Serialize(exec.GetProfile(), FezdJsonContext.Default.AutomationProfileDto);
                case "doctor":
                    return JsonSerializer.Serialize(exec.Doctor(new DoctorOptionsDto
                    {
                        Simulator = Bool(args, "simulator"),
                        TargetAddress = Str(args, "target"),
                        Port = Int(args, "port", 502),
                        TestProjectPath = Str(args, "testProject")
                    }), FezdJsonContext.Default.DoctorReportDto);
                case "simulator_status":
                    return JsonSerializer.Serialize(exec.SimulatorStatus(), FezdJsonContext.Default.SimulatorStatusDto);
                case "simulator_stop":
                    return JsonSerializer.Serialize(exec.SimulatorStop(), FezdJsonContext.Default.SimulatorStopResultDto);
                case "job_status":
                    return JsonSerializer.Serialize(exec.GetJob(Require(args, "jobId")), FezdJsonContext.Default.JobStatusDto);
                case "session_status":
                    return JsonSerializer.Serialize(exec.GetSession(Require(args, "sessionId")), FezdJsonContext.Default.SessionStatusDto);
                case "cancel":
                    return JsonSerializer.Serialize(exec.CancelSession(Require(args, "sessionId")), FezdJsonContext.Default.SessionStatusDto);
                case "build":
                    return JsonSerializer.Serialize(exec.Build(new BuildRequestDto
                    {
                        ZefPath = Require(args, "zefPath"),
                        OutputStuPath = Str(args, "out"),
                        SaveStu = Bool(args, "stu") || !string.IsNullOrEmpty(Str(args, "out"))
                    }), FezdJsonContext.Default.JobResultDto);
                case "export":
                    return JsonSerializer.Serialize(exec.Export(new ExportRequestDto
                    {
                        ZefPath = Require(args, "zefPath"),
                        OutputDir = Str(args, "out"),
                        SaveStu = Bool(args, "stu", true),
                        SaveSta = Bool(args, "sta")
                    }), FezdJsonContext.Default.JobResultDto);
                case "deploy":
                {
                    bool simulator = Bool(args, "simulator");
                    string target = Str(args, "target");
                    if (simulator && string.IsNullOrWhiteSpace(target))
                        target = "127.0.0.1";
                    return JsonSerializer.Serialize(exec.Deploy(new DeployRequestDto
                    {
                        ZefPath = Require(args, "zefPath"),
                        TargetAddress = target,
                        Target = simulator ? TargetKindDto.Simulator : TargetKindDto.Plc,
                        Run = Bool(args, "run"),
                        Force = Bool(args, "force")
                    }), FezdJsonContext.Default.JobResultDto);
                }
                case "tags_read":
                    return JsonSerializer.Serialize(exec.ReadTags(ParseRead(args)), FezdJsonContext.Default.ModbusTagReadResultDto);
                case "tags_write":
                    return JsonSerializer.Serialize(exec.WriteTags(ParseWrite(args)), FezdJsonContext.Default.ModbusTagWriteResultDto);
                default:
                    throw new RemoteCommsException("Unknown MCP tool '" + name + "'.", FezdExitCodes.UsageError);
            }
        }

        private static ModbusTagReadRequestDto ParseRead(JsonElement args)
        {
            var req = new ModbusTagReadRequestDto
            {
                Host = Str(args, "host"),
                Port = Int(args, "port", 0),
                WordOrder = Str(args, "wordOrder")
            };
            string tags = Str(args, "tags");
            if (!string.IsNullOrWhiteSpace(tags))
            {
                foreach (string part in tags.Split(','))
                {
                    string t = part.Trim();
                    if (t.Length == 0) continue;
                    req.Tags.Add(new ModbusTagSpecDto { Address = t, Type = Str(args, "type") });
                }
            }
            else
            {
                req.Tags.Add(new ModbusTagSpecDto
                {
                    Address = Require(args, "address"),
                    Type = Str(args, "type")
                });
            }
            return req;
        }

        private static ModbusTagWriteRequestDto ParseWrite(JsonElement args)
        {
            JsonElement value = default;
            if (args.ValueKind == JsonValueKind.Object && args.TryGetProperty("value", out JsonElement v))
                value = v;
            return new ModbusTagWriteRequestDto
            {
                Host = Str(args, "host"),
                Port = Int(args, "port", 0),
                WordOrder = Str(args, "wordOrder"),
                Tags = new List<ModbusTagWriteItemDto>
                {
                    new ModbusTagWriteItemDto
                    {
                        Address = Require(args, "address"),
                        Type = Str(args, "type"),
                        Value = value
                    }
                }
            };
        }

        private static string Require(JsonElement args, string name)
        {
            string v = Str(args, name);
            if (string.IsNullOrWhiteSpace(v))
                throw new RemoteCommsException("Missing required argument '" + name + "'.", FezdExitCodes.UsageError);
            return v;
        }

        private static string Str(JsonElement args, string name)
        {
            if (args.ValueKind != JsonValueKind.Object)
                return null;
            if (!args.TryGetProperty(name, out JsonElement v))
                return null;
            return v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString();
        }

        private static bool Bool(JsonElement args, string name, bool fallback = false)
        {
            if (args.ValueKind != JsonValueKind.Object)
                return fallback;
            if (!args.TryGetProperty(name, out JsonElement v))
                return fallback;
            if (v.ValueKind == JsonValueKind.True) return true;
            if (v.ValueKind == JsonValueKind.False) return false;
            bool parsed;
            if (v.ValueKind == JsonValueKind.String
                && bool.TryParse(v.GetString(), out parsed))
                return parsed;
            return fallback;
        }

        private static int Int(JsonElement args, string name, int fallback)
        {
            if (args.ValueKind != JsonValueKind.Object)
                return fallback;
            if (!args.TryGetProperty(name, out JsonElement v))
                return fallback;
            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int n))
                return n;
            int parsed;
            if (v.ValueKind == JsonValueKind.String
                && int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                return parsed;
            return fallback;
        }
    }
}
