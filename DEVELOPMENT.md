# Ghayl Docs development

[English handbook](docs/en/development.md) · [دليل التطوير](docs/ar/development.md) · [Checks](docs/en/testing.md)

Use the prepared solution `src/GhaylDocs.slnx` and work on a feature branch. Check the source baseline in [product.json](product.json) and follow [AGENTS.md](AGENTS.md). The product module is `Workflows`. The tenant page starts at `clients/dashboard/src/pages/docs/page.tsx`.

```sh
dotnet restore src/GhaylDocs.slnx
dotnet build src/GhaylDocs.slnx -c Release -warnaserror
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
```

## Local documentation

```sh
npm install --ignore-scripts
npm run docs:build
```

Open `site/index.html`. Keep both guides and the rendered tree in sync. Confirm source links and RTL layout after any page change. Retain the foundation and font licenses.
