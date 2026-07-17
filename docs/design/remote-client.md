# FEZD client (`fezd-client`)

`Fezd.Remote` builds **`fezd-client`**: a self-contained Native AOT binary that
drives a Windows **`fezd-server`** gateway over HTTPS. It runs on Linux, macOS,
and Windows. It has **no UDE**, **no Control Expert GUI automation**, and **no**
.NET Framework dependency — only HTTP remote control.

## How it fits together

```
Your PC / CI (fezd-client)                 Windows host (fezd-server)
--------------------------                 ---------------------------
fezd-client (Native AOT)  ──HTTPS (pinned)──▶  fezd-server serve
  RemoteFezdExecutor                             GatewayServer
    deploy → POST /sessions                        └──▶ exclusive lease queue
                                                   └──▶ UDE COM / CE GUI ──▶ PLC
```

| Component | Role |
|---|---|
| `Fezd.Contracts` | DTOs (incl. session lease), shared command catalog/help, AOT-safe JSON context |
| `Fezd.Client` | `RemoteFezdExecutor` + `ConnectionFile` (`net48;net8.0`) |
| `Fezd.Remote` | `fezd-client` entry point — remote-only verb surface |
| `Fezd.Cli` | `fezd-server` entry point — local UDE/CE + gateway host (**no `--remote`**) |

Remote control belongs to **`fezd-client` only**. Passing `--remote` /
`--connection` to `fezd-server` is rejected.

## Remote-control mode

- Only `Remote`/`Both` verbs: `doctor`, `build`, `deploy`, `export`, `ping`,
  plus `platforms`/`about`/`help`.
- Windows-only verbs (`install`, `register`, `serve`, `service`, …) are hidden
  and fail with a clear message.
- Every operational verb needs a gateway: `--connection <file>`, or
  `--remote` + token + pin (or the matching `FEZD_*` env vars).
- **`deploy` uses the sessions API** (exclusive lease + event poll). Build/export
  still use jobs. Exit codes match the server (`Fezd.Contracts.FezdExitCodes`).

## Trust + auth flags

| Flag / env | Meaning |
|------------|---------|
| `--connection <file>` | Connection env file from `fezd-server license issue` (`FEZD_URL`, `FEZD_TOKEN`/`FEZD_LICENSE`, `FEZD_PIN`). Also: `FEZD_CONNECTION`. |
| `--remote <url>` | Gateway base URL (overrides file/env). Alias source: `FEZD_URL`. |
| `--token <value>` / `--license <value>` | Scoped bearer license. Env: `FEZD_TOKEN` or `FEZD_LICENSE`. |
| `--pin <sha256>` | Pin the gateway leaf certificate by SHA-256. Env: `FEZD_PIN`. |
| `--ca-cert <file>` | Trust a CA/self-signed cert the server must chain to (alternative to pin). |

**Fail-closed pin:** for any **non-loopback** gateway host, `--pin` or
`--ca-cert` is required (or `FEZD_PIN` in the connection file / environment).
Loopback/`localhost` may omit the pin for local testing.

`fezd-server serve` / `license issue` print the certificate pin; copy it into
the connection file or the client's `--pin`.

## Diagnostics

`fezd-client ping` (alias `remote check`) walks TCP → TLS → pin → bearer `whoami`.

```bash
fezd-client ping --connection ./client.fezd.env
```

## Building

Native AOT cannot cross-compile — publish on the target OS (or use release assets):

```bash
# Linux
dotnet publish src/Fezd.Remote/Fezd.Remote.csproj -c Release -f net8.0 -r linux-x64 \
  -p:PublishAot=true --self-contained -o dist/linux-x64
# -> dist/linux-x64/fezd-client

# macOS (Apple Silicon)
dotnet publish src/Fezd.Remote/Fezd.Remote.csproj -c Release -f net8.0 -r osx-arm64 \
  -p:PublishAot=true --self-contained -o dist/osx-arm64
# -> dist/osx-arm64/fezd-client

# Windows (on a Windows machine)
dotnet publish src/Fezd.Remote/Fezd.Remote.csproj -c Release -f net8.0 -r win-x64 \
  -p:PublishAot=true --self-contained -o dist/client-win-x64
# -> dist/client-win-x64/fezd-client.exe
```

Do **not** pass `-p:PublishSingleFile` with `PublishAot`.

Release assets: `fezd-client-linux-x64`, `fezd-client-osx-arm64`,
`fezd-client-win-x64.zip`.
