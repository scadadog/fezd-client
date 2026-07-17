# Releasing fezd-client

1. Bump `<FezdVersion>` in `Directory.Build.props`.
2. Add a `## [X.Y.Z]` section to `CHANGELOG.md`.
3. Commit on `main`.
4. Tag and push: `git tag vX.Y.Z && git push origin vX.Y.Z`.
5. `.github/workflows/release.yml` builds Native AOT assets and creates the
   GitHub Release.

After a contracts-breaking release, update the **fezd-server** submodule pin to
the new tag before shipping a matching server release.
