# CI/CD

Two GitHub Actions workflows, both building `Net/TStuff.sln` in one pass.

| Workflow | Trigger | Steps |
| --- | --- | --- |
| `tstuff-net-pr.yml` | pull request | restore → build → test |
| `tstuff-net-ci.yml` | push to `main` | restore → build → test → pack → push to nuget.org |

Both start a `postgres:16` service for the Postgres integration tests; the Mongo tests start their own container through Testcontainers.

## Publishing

- Feed: **nuget.org** (public, no credentials needed to restore).
- Auth: [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing). `NuGet/login@v1` swaps the job's GitHub OIDC token for a short-lived nuget.org API key, so no API key is stored in the repository. It needs:
  - a Trusted Publishing policy on nuget.org for owner `nahueltaibo`, repository `tstuff-infrastructure`, workflow `tstuff-net-ci.yml`;
  - the repository variable `NUGET_USER` set to the nuget.org profile name that owns the policy;
  - `permissions: id-token: write` on the job (already set).
- Version: `1.1.${{ github.run_number }}`, set as the `VERSION` env var. All libraries are versioned and released together.
- Packed projects are listed explicitly in the Pack step; test projects set `IsPackable=false`.
- Symbols ship as `.snupkg` alongside each `.nupkg`; `--skip-duplicate` makes re-runs safe.

Shared package metadata (authors, MIT license, repository URL, README) lives in `Net/Directory.Build.props`.

## Target frameworks

Libraries multi-target `net10.0;net11.0`. The `net10.0` build keeps the dependency set existing consumers already run on; the `net11.0` build uses the matching 11.x Microsoft.Extensions / EF Core / Npgsql releases. Test projects run on `net11.0`. CI installs the .NET 11 SDK, which builds both.

## Dependabot

`.github/dependabot.yml` keeps NuGet dependencies current. Version bump PRs land through the same PR workflow. Bumps to the `net10.0`-conditioned references should stay on 10.x.
