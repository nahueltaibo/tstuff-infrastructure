# CI/CD

Two GitHub Actions workflows, both driving thin composite actions under `.github/actions/`.

| Workflow | Trigger | Composite action | Steps |
| --- | --- | --- | --- |
| `tstuff-net-pr.yml` | pull request | `build-test` | restore → build → test (test step skipped when no test project is given) |
| `tstuff-net-ci.yml` | push to `main` | `build-test-pack-publish` | build → test → pack → `dotnet nuget push` |

Each package is processed as its own step with an explicit project path, so adding a project means editing both workflows.

## Publishing

- Feed: GitHub Packages, `https://nuget.pkg.github.com/nahueltaibo/index.json`
- Auth: `secrets.CD_PAT` for push, `secrets.GITHUB_TOKEN` for the source
- Version: `1.1.${{ github.run_number }}`, set as the `VERSION` env var
- `--skip-duplicate` on push

## Both workflows are currently failing

Runs on `main` have failed at the first project step for a long stretch, in roughly 20 seconds. Two independent causes:

**1. Project paths are stale.** The workflows still name pre-rename projects:

| Workflow references | Actual project |
| --- | --- |
| `Net/TStuff.Model` | removed — merged into `TStuff.Domain` |
| `Net/TStuff.Business` | removed |
| `Net/TStuff.Data.Mongo` | `Net/TStuff.Infrastructure.Data.Mongo` |
| `Net/TStuff.WebApi` | `Net/TStuff.Presentation.WebApi` |

They also never build `TStuff.Domain`, `TStuff.Infrastructure.Data.Postgres`, `TStuff.Notifications.Smtp`, or `TStuff.Infrastructure.Smtp`.

**2. The SDK version is wrong.** `DOTNET_VERSION: '9.x'`, but every project targets `net10.0`.

Fixing this means updating both workflows together — and note that the per-project step list is why the drift went unnoticed; building `TStuff.sln` once would not have.

## Integration tests in CI

The workflows only run the test projects passed as `test-project-path`. The Postgres integration tests need a live server (no `services:` block is configured), and the Mongo tests need Docker. See [testing.md](testing.md) before adding either to a workflow.

## Dependabot

`.github/dependabot.yml` keeps NuGet dependencies current. Version bump PRs land through the same PR workflow.
