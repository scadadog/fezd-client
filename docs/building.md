# fezd-client — build & test

## Layout

```
fezd-client/
├── fezd-client.sln
├── Directory.Build.props      # FezdVersion
├── src/
│   ├── Fezd.Contracts/        # wire protocol (DTOs, CLI catalog, CertPin)
│   ├── Fezd.Client/           # RemoteFezdExecutor HTTP library
│   └── Fezd.Remote/           # -> fezd-client (Native AOT)
└── tests/
    ├── Fezd.Contracts.Tests/
    └── Fezd.Client.Tests/
```

## Prerequisites

- .NET 8 SDK (Native AOT publish requires the target OS — no cross-compile).

## Tests

```bash
dotnet test tests/Fezd.Contracts.Tests/Fezd.Contracts.Tests.csproj -c Release
dotnet test tests/Fezd.Client.Tests/Fezd.Client.Tests.csproj -c Release
```

## Publish

```bash
# Linux
dotnet publish src/Fezd.Remote/Fezd.Remote.csproj -c Release -f net8.0 -r linux-x64 \
  -p:PublishAot=true --self-contained -o dist/linux-x64

# macOS (Apple Silicon)
dotnet publish src/Fezd.Remote/Fezd.Remote.csproj -c Release -f net8.0 -r osx-arm64 \
  -p:PublishAot=true --self-contained -o dist/osx-arm64

# Windows (on a Windows machine)
dotnet publish src/Fezd.Remote/Fezd.Remote.csproj -c Release -f net8.0 -r win-x64 \
  -p:PublishAot=true --self-contained -o dist/win-x64
```

## Versioning

Bump `<FezdVersion>` in `Directory.Build.props` and add a `CHANGELOG.md` section
before tagging. Private **fezd-server** pins this tag as its Contracts submodule.
