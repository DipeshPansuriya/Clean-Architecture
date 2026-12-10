# Security policy

## Report a vulnerability
Use GitHub private vulnerability reporting: Security tab, "Report a vulnerability". Please do not open a public issue for a security problem.

## Controls that exist today (each names the file or setting that enforces it)
- Code scanning: CodeQL for C# and GitHub Actions on push, PR and weekly (`.github/workflows/codeql.yml`).
- Dependency updates: Dependabot for NuGet and GitHub Actions, grouped weekly (`.github/dependabot.yml`); Dependabot security updates enabled.
- New vulnerable dependencies in a PR fail the `dependency-review` job (`.github/workflows/dependency-review.yml`).
- Vulnerable or end-of-life packages fail the build: NuGet audit, NU1901-NU1904 and NETSDK1138 as errors (`Directory.Build.props`).
- Workflow hardening: actions pinned to a commit SHA, least-privilege `permissions:`, checked by the `workflow-hygiene` job.
- Secret scanning and push protection are enabled in the repository settings. Secrets are read from environment variables, and the APIs refuse to start when one is missing (see README, Configuration).
- Code owners are declared in `.github/CODEOWNERS`.

## Planned, not yet in place
- Nullable reference types and warnings-as-errors for the whole solution (about 160 build warnings remain).
- Coverage floor in CI.
