# Changelog

Notable changes to **fezd-client**.

## [Unreleased]

### Added

- **`fezd-client mcp`** — stdio MCP adapter for AI agents. Verifies the license
  (`whoami` + `profile`) before listing tools; Control-scope tools stay off
  unless `--allow-control`. The gateway has no `/mcp` URL; this client is the
  auditable entryway. REST calls are stamped `X-Fezd-Client: mcp`.

## [2.4.1]

### Added

- **Gateway automation profile:** `GET /api/v1/profile` is deserialized as
  `AutomationProfileDto`. `fezd-client health` prints vendor, toolchain, and
  simulator families when the gateway reports them. `fezd-client platforms`
  lists the connected host's catalog instead of a hardcoded Modicon table.

### Changed

- Offline `platforms` copy is vendor-neutral: controller support depends on
  the connected FEZD gateway (`--connection` / `FEZD_URL`).

## [2.4.0]

### Added

- **`fezd-client doctor`** — run gateway host validation over HTTPS
  (`GET /api/v1/doctor`). `--test-project` is a path on the gateway.
  `--app-password` / `--app-password-old` are rejected (deep password checks
  stay on `fezd-server doctor`).
- **`--no-sim-restart` on remote deploy:** `CreateSessionRequest.restartSimulator`
  is sent to the gateway (default true). Use `--no-sim-restart` to keep a seeded
  simulator instead of recycling sim.exe.

### Changed

- README command list: `health`, `doctor`, `deploy`, `build`/`export`, `cancel`,
  `sim stop|status`, `update`. TLS pin is documented as optional.

- **Full project build error list on the client:** when a deploy fails with
  Control Expert build exit code 6, every line of the server build report is
  printed (`FATAL: …`), and `build-errors.txt` is downloaded when the gateway
  exposes it as a session artifact.

- **Project build failures show as CRITICAL on the client:** when the gateway
  reports a Control Expert `BuildAll` failure (exit code 6), `fezd-client`
  prints a `CRITICAL: PROJECT BUILD FAILED` banner clarifying this is a problem
  in the PLC/project code being deployed — not FEZD automation — and amplifies
  streamed `fatal`/`error` build lines the moment they arrive so they are not
  lost among session info noise.

### Added

- **`fezd-client sim stop|status`** — stop the gateway-hosted Control Expert
  PLC Simulator early (cuts the idle-shutdown wait) or check status. Uses
  `POST /api/v1/simulator/stop` and `GET /api/v1/simulator` (Control / Read
  scopes). Remote `sim start` is rejected; `--simulator` deploy auto-starts
  the sim on the server.

### Fixed

- **`fezd-client update`:** a leftover `<exe>.old` from a previous self-update
  no longer fails the Windows binary swap with “file already exists”. Stale
  `.old`/`.new` leftovers are cleaned best-effort; if a backup is still locked,
  the swap uses a unique `.old-<timestamp>` name.

### Changed

- **Quiet default logging:** HTTP wire traces stay behind `--debug`/`--trace`.
  Server `debug`/`trace` session `log.line` events are hidden unless
  `--verbose`/`-v` (or `--debug`/`--trace`). Info/warn/error always show.
- On `session.completed` failure (including project open/import), follow stops
  immediately and `Finish` returns the non-zero exit code (`ERROR: …`).

### Added

- **Chunked `.zef` upload** for corp-proxy paths: projects larger than the
  route-aware chunk size are sent as multiple PUTs, reassembled
  and SHA-256-verified on the gateway. Progress logs `part k of N`; on timeout/
  disconnect the client aborts the session and performs one full resend.
- Upload chunks default to 16 MiB for direct connections and 1 MiB when the
  system proxy applies. `--upload-chunk-kb <n>` overrides the automatic size.
- `ping` reports whether the gateway route is direct or through a system proxy
  and tests the route's actual first TCP hop.
- `--no-chunked-upload` — force single-shot `POST /api/v1/projects`.
- `--remote-timeout` help clarifies it applies **per HTTP request** (each part).
- **`fezd-client update`** — download and install the latest release for this
  OS/arch from GitHub Releases (checksum-verified).
- Best-effort update notice on other commands when a newer release exists
  (`Update available… Run: fezd-client update`). Opt out with
  `FEZD_SKIP_UPDATE_CHECK=1`.

### Changed

- Shared catalog: `fezd-server serve` documents service install/start/stop/
  restart/status/foreground; the separate `service` verb is removed from help
  (still rejected as host-only on fezd-client).

## [2.3.3] - 2026-07-17

### Fixed

- `ping` / remote verbs accept a `.fezd.env` path as a positional
  (`fezd-client ping ./client.fezd.env`) in addition to `--connection`.
- Clearer errors when `--connection` has no path, or the file lacks `FEZD_URL`.
- Connection file parser accepts `export KEY=`, UTF-8/UTF-16 BOM, and strips
  zero-width characters that broke key matching.

### Changed

- Client help/about lead with **PLC Simulator for Copia Actions** (no EcoStruxure
  tagline). Remote command copy clarifies gateway upload; examples prefer
  `ping` and `deploy --simulator`.
- `platforms` client note avoids vendor tooling branding.

## [2.3.2] - 2026-07-17

### Changed

- Version bump for release packaging.

## [2.3.1] - 2026-07-16

### Changed

- Non-loopback gateways no longer require `--pin` / `FEZD_PIN`. Credentials are
  `FEZD_URL` + `FEZD_TOKEN`; TLS uses the OS trust store (Let's Encrypt / corp
  inspection roots). `--pin` remains as deprecated legacy for direct self-signed.
- `ping` soft-fails direct TCP so corp HTTP-proxy-only egress still reaches
  `/healthz`; success no longer requires the TCP rung.
- System HTTP(S) proxy is honored by default; `--no-proxy` forces direct connect.
- Large uploads set `ExpectContinue = false` for picky corp proxies.

## [2.3.0] - 2026-07-16

### Added

- `health` command (aliases: `ping`, `remote`) for gateway reachability checks.
- Help accepts `?` / `-?` in addition to `help` / `--help` / `-h`.
- `about` and help footer show SCADADOG LLC attribution
  (`https://www.scadadog.com`, `info@scadadog.com`, Copyright © 2024–2026).

### Changed

- Marketed as **PLC Simulator for Copia Actions**; README documents `.zef`
  prerequisite and future `.stu`/`.sta` + repo-source compile support.
- Client `doctor` removed from the remote surface (host doctor stays on
  `fezd-server`).
- Client `about` / README: no liability for project files; keep projects under
  version control; use at your own risk.
- Help Options lists and command copy clarify `.zef` is required today.

## [2.2.3] - 2026-07-16

### Added

- `cancel <session-id>` to cancel a queued or running deploy session on the gateway.
- `--remote-timeout` global option (HTTP client timeout for gateway calls).

### Changed

- Client help hides host-only globals (`--config`, `--com-timeout`, `--log-level`,
  `--verbose`, `--json`) and LocalOnly command options such as `--mode`.
- Help Options lists are derived from the shared catalog (filtered by remote mode).
- Doctor / platforms copy no longer implies local UDE on the client.
- `--test-project` documented as a path on the gateway host.

### Fixed

- Fail closed on unsupported remote flags: `--mode`, `--no-download`, and doctor
  `--app-password` (previously accepted then silently ignored).
- Reject non-loopback `http://` gateway URLs (HTTPS required off-loopback).
- Host-only verb rejection is driven by the command catalog (including aliases).

## [2.2.0] - 2026-07-15

Initial public repository split (client + shared contracts).
