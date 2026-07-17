# fezd-client

**fezd-client** is the remote-control utility for [FEZD](https://scadadog.com) (FEZ Dispenser).
It drives a Windows **fezd-server** gateway over HTTPS (certificate-pinned) and runs
on Linux, macOS, and Windows as a Native AOT binary.

This repository is the **public** home of:

| Project | Role |
|---|---|
| `Fezd.Contracts` | Shared DTOs, CLI catalog, exit codes, AOT-safe JSON (wire protocol) |
| `Fezd.Client` | `RemoteFezdExecutor` HTTP library |
| `Fezd.Remote` | `fezd-client` entry point |

The Windows host (`fezd-server`, UDE / Control Expert automation) lives in a
**private** repository. You need a reachable fezd-server gateway (and a connection
file from `fezd-server license issue`) to run operational commands.

## Quick start

```bash
# From a connection file minted by fezd-server:
fezd-client ping --connection ./client.fezd.env
fezd-client doctor --connection ./client.fezd.env
fezd-client deploy project.zef --connection ./client.fezd.env --run
```

Connection files use `FEZD_URL`, `FEZD_TOKEN` (or `FEZD_LICENSE`), and `FEZD_PIN`.

## Documentation

| Doc | Purpose |
|---|---|
| [`docs/design/remote-client.md`](docs/design/remote-client.md) | Architecture, flags, trust model |
| [`docs/design/openapi.yaml`](docs/design/openapi.yaml) | Gateway HTTP API contract |
| [`docs/building.md`](docs/building.md) | Build & test from source |
| [`docs/releasing.md`](docs/releasing.md) | Tag and publish releases |
| [`CHANGELOG.md`](CHANGELOG.md) | Notable changes per version |

## Compatibility

`Fezd.Contracts` in this repo is the canonical wire protocol. Private **fezd-server**
pins a release tag of this repository via git submodule. Breaking DTO / OpenAPI
changes bump the major version and require a coordinated server pin update.

## License

Copyright © 2026 SCADADOG LLC. All rights reserved.
