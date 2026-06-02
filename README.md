# Azure Cloud Translator

Multi-agent system that converts AWS or GCP architectures to Azure equivalents — routed through the *other* hyperscaler as an intermediate hop (AWS → GCP → Azure, or GCP → AWS → Azure). Built on **Microsoft Agent Framework** with **Microsoft Foundry** models, deployed via **Bicep + azd**.

## What it does

Given a textual or diagrammatic AWS/GCP architecture, the system:

1. **Parses** the input (text prompt or PNG/JPG/SVG/Excalidraw/Mermaid diagram) into a canonical `ArchitectureGraph`.
2. **Translates** it twice — first to the opposite hyperscaler (sanity check / triangulation), then to Azure.
3. **Generates** for the user a downloadable bundle: Bicep + Terraform skeletons, service mapping table, Mermaid diagram, cost estimate, WAF review.
4. **Learns** from 👍/👎 feedback via Cosmos DB + Foundry continuous evaluation + Prompt Optimizer.

## Architecture (this app)

- **API** — .NET 10, ASP.NET Core Minimal APIs, Microsoft Agent Framework workflows.
- **Web** — Next.js (App Router) + Tailwind, Excalidraw + React Flow, MSAL React for Entra single-tenant auth.
- **Models** — Microsoft Foundry deployments: `gpt-4.1`, `gpt-4.1-mini`, `text-embedding-3-large`.
- **Knowledge** — Azure AI Search (Standard, semantic ranker) grounded on machine-readable IaC schemas (botocore, googleapis, azure-rest-api-specs, bicep-types-az, Terraform provider schemas) + curated cross-cloud mappings + WAF frameworks.
- **Memory** — Cosmos DB for NoSQL (serverless): conversations, runs, feedback, learned-patterns.
- **Infra** — Bicep-only, subscription-scope, deployed via `azd up`. Managed Identity everywhere.

## Repo layout

```
api/      .NET 10 backend (agents, workflows, API)
web/      Next.js frontend (chat UI, diagram upload, results)
infra/    Bicep modules (main.bicep is subscription-scope)
kb/       Knowledge ingesters + AI Search schema + curated mappings
eval/     Golden datasets + eval harness + smoke tests
docs/     Architecture decisions, diagrams, runbooks
.github/  CI workflows (bicep-validate, api-ci, web-ci, kb-index, deploy, eval)
```

## Getting started

### Prerequisites

- .NET 10 SDK
- Node.js 22+ / npm
- Azure CLI 2.65+ with `az bicep` extension
- Azure Developer CLI (azd) 1.25+
- A subscription you own (Plan calls for `admin@MngEnvMCAP737206.onmicrosoft.com`)
- GitHub CLI (for pushing the repo)

### Local dev (after scaffold)

```bash
# Build everything
dotnet build api/CloudTranslator.sln
(cd web && npm install && npm run dev)

# Validate infra
az bicep build --file infra/main.bicep
```

### Deploy

```bash
azd auth login
azd up   # provisions infra + deploys api + web
```

`azd down --purge` removes everything (including soft-deleted Key Vault + Foundry).

## Status

🚧 **Phase 0 — Foundation.** See [docs/plan.md](docs/plan.md) for the full roadmap.

## License

MIT — see [LICENSE](LICENSE).
