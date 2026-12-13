# Ghayl Docs

[العربية](README.ar.md) · [GitHub](https://github.com/GhaylStack/ghayl-docs) · [Actions](https://github.com/GhaylStack/ghayl-docs/actions)

A registry officer can link an outgoing draft to approved correspondence in the same unit and review the attachment history.

**Private development build** · Documents and correspondence · `/docs`

## Run locally

Use the prepared checkout with the generated solution and migration. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/docs` · Check the assigned port in Aspire.

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path. Use a test account with Files upload and read access.

`Permissions.Workflows.Request` · `Files` (PDF)

## First check

Register incoming mail. Check that submission fails without an eligible private PDF. Approve it before linking an outgoing draft.

Registration does not confirm delivery. Header and trailer checks cannot establish PDF safety. Development uses a simulated scanner. Outside Development a real scanner is required. Legal retention and disposition are deferred.

## Handbook

[Introduction](docs/en/introduction.md) · [Quick start](docs/en/quickstart.md) · [User guide](docs/en/product.md) · [Architecture](docs/en/architecture.md) · [Development](docs/en/development.md) · [Testing](docs/en/testing.md) · [Deployment](docs/en/deployment.md) · [Known limitations](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

Build the local handbook with `npm install --ignore-scripts` then `npm run docs:build`. Open `site/index.html`.

[Competitor research](docs/research/competitors.md) · [Verification status](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
