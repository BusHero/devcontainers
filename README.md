# Dev Container Features and Template

The repo contains private features and templates used by me. Use at your own risk


## Pipeline

CI logic lives in [`build/`](build), a [ModularPipelines](https://github.com/thomhurst/ModularPipelines) 4 project (requires the .NET 11 SDK pinned in `global.json`). Pick what to run with `--categories` (or `--module`); everything else is passed to the modules as settings:

| Command | What it does |
| --- | --- |
| `dotnet run --project build -- --categories changes` | Detect changed features/templates and write them to `GITHUB_OUTPUT` (add `--all true` to select everything) |
| `dotnet run --project build -- --categories test-feature --feature bash` | Run `devcontainer features test` for one feature |
| `dotnet run --project build -- --categories test-template --template texlive-alpine` | Build a template's dev container and run its tests |
| `dotnet run --project build -- --categories release-feature --feature bash` | Bump the version, regenerate the README, commit, tag and push |
| `dotnet run --project build -- --categories publish-features` | Publish all features to GHCR |
| `dotnet run --project build -- --categories publish-templates` | Publish all templates to GHCR |

`--list-modules` shows every module and its dependencies, and `--dry-run` prints the plan without running anything. Pipeline tests: `dotnet test devcontainers.sln`.
