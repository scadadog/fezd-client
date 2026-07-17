# Changelog

All notable changes to **fezd-client** (and the shared `Fezd.Contracts` wire
protocol) are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Each released version corresponds to a git tag `vX.Y.Z` and a GitHub Release.
See [docs/releasing.md](docs/releasing.md) for how a release is cut.

## [Unreleased]

### Changed

- Repository split: public **fezd-client** owns Contracts + Client + Remote;
  Windows **fezd-server** is private and consumes Contracts via git submodule.
- `CertPin.Normalize` moved into `Fezd.Contracts` so server and client share one
  pin format without a Client→Cli dependency.

## [2.2.0] - 2026-07-15

### Changed

- Help and docs prefer `fezd-client --connection` for remote control.

## [2.1.0] - 2026-07-15

### Added

- **`fezd-client --connection <file>`** (and `--license` alias for the token):
  fail-closed TLS pin/CA for non-loopback hosts. Remote deploy uses sessions.

## [2.0.0] - 2026-07-14

### Changed

- **Client / server product split:** remote-control ships as **`fezd-client`**
  (`Fezd.Remote`, .NET 8 Native AOT) for Linux, macOS, and Windows.
