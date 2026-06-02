# Plan: Cloud Translator (AWS/GCP → Azure)

Multi-agent system that ingests AWS or GCP architecture (diagram, IaC, or text) and produces a fully-translated Azure architecture — going through the *other* hyperscaler as an intermediate "lens" before landing on Azure. Powered by Microsoft Agent Framework (.NET 10), grounded in a curated Azure AI Search knowledge base, with Cosmos DB for per-user memory + a feedback-driven learning loop. Surfaces as both a chat agent and a Next.js drag-and-drop UI.

> **Authoritative source.** This file is the in-repo source of truth. Mirror of `/memories/session/plan.md` produced during planning, normalized to .NET 10 (the SDK actually installed at scaffold time).

---

## Decisions (locked from intake)

- **Backend:** .NET 10 + ASP.NET Core Minimal APIs + Microsoft Agent Framework (`Microsoft.Agents.AI`) wired to **Microsoft Foundry** model deployments (no direct Azure OpenAI account usage).
- **Frontend:** Next.js (App Router) + Tailwind + Excalidraw + React Flow.
- **Diagram I/O:** Inputs = PNG / JPG / PDF / draw.io XML. Outputs = Mermaid, draw.io XML, Azure-iconed PNG (Azure Architecture Center icon set).
- **Translation artifacts (every run):** service mapping table, redrawn Azure diagram, Bicep + Terraform skeletons, cost comparison, Well-Architected review, region/network/identity mapping notes.
- **Intermediate hops:** *Full artifacts* generated for the intermediate cloud (AWS → GCP → Azure **or** GCP → AWS → Azure), so users can audit reasoning. User can collapse intermediate view in UI.
- **Knowledge base:** Azure AI Search (hybrid vector + keyword) seeded from a curated mapping corpus.
- **Memory:** Azure Cosmos DB for NoSQL — conversations, runs, feedback, learning signals.
- **Hosting:** App Service (Linux, .NET 10) for API; Static Web Apps for frontend.
- **Auth:** Entra ID single-tenant, MSAL on frontend, JWT bearer on API; per-user history.
- **GitHub repo:** `patmeh1/azure-cloud-translator` (private).
- **Azure subscription:** `admin@MngEnvMCAP737206.onmicrosoft.com`.

---

## Deployment model — Bicep-only, azd-driven

**Important disambiguation:** there are *two* IaC concerns in this project. Don't conflate them.

| Concern | What | Where |
|---|---|---|
| **Our app's own infra** | Provisions the Foundry project, App Service, AI Search, Cosmos, Storage, Key Vault, etc. | `/infra/**` — **Bicep only**, deployed via `azd up` |
| **IaC we *generate* for users** | Output of `IaCGeneratorAgent` per translation run — Bicep + Terraform skeletons of the Azure equivalent of their AWS/GCP design | Returned in the result `.zip`, never deployed by our service |

**Why Bicep for our own infra:** azd-native, no provider state to manage, AVM modules align with everything the Azure Specialist Agent recommends (eat our own dogfood), `bicep build` runs in CI for free, and the Foundry/Cognitive Services resource shapes are first-class.

**Deployability checklist (enforced in CI):**

- `az bicep build --file infra/main.bicep` → 0 warnings/errors.
- `az deployment sub validate` and `az deployment sub what-if` against the target subscription before every deploy.
- `azd up --no-prompt` succeeds from a clean shell (no manual portal steps).
- All resources reachable end-to-end via Managed Identity only — no connection strings or keys in app settings.
- Idempotent: re-running `azd up` is a no-op when nothing changed.
- `azd down --purge` cleanly removes everything (including soft-deleted Key Vault + Foundry resource).
- **Subscription-level deployment** (`targetScope = 'subscription'`) so the resource group itself is part of the Bicep, not a precondition.

For full agent topology, knowledge base architecture, phases 0-9, and verification steps, see the planning history. This file will be expanded as each phase lands.

---

## Frontend surface (Phase 0.5)

The Next.js app under [web/](../web/) is a multi-page workspace, not just a marketing page. Phase 0.5 adds the navigation skeleton and four feature pages so reviewers can click around even before the agents are wired.

| Route | Purpose | Phase 0.5 state | Phase 1 plan |
|---|---|---|---|
| `/` | Landing — value prop + agent topology | Built, static content | Add live "system status" badge from `/health` |
| `/translate` | Drop a diagram / IaC / prose, kick off a translation run | Built with mock submit handler (no API call yet) | Wire to `POST /api/runs`, swap mock to `react-dropzone` |
| `/dashboard` | Per-user list of past runs with **per-run cost**, status, source→target clouds | Built with seeded mock data | Hydrate from `GET /api/runs?userId=me` |
| `/runs/[id]` | Single run detail — mapping table, diagram preview, IaC tabs (Bicep / Terraform), cost breakdown, WAF findings | Built with mock data + tabs | Hydrate from `GET /api/runs/{id}`; embed Excalidraw |
| `/help` | Help + troubleshooting guide (auth, quotas, region availability, common errors) | Built as a static reference doc | Add KB-search-backed FAQ section |

**Per-run cost surface.** Every run carries a `costSummary` object with `{ inputTokens, outputTokens, embeddingTokens, searchQueries, modelCostUsd, searchCostUsd, totalUsd }`. The Dashboard sums totals across the user's runs; the Run Detail page shows the breakdown by model deployment (`gpt-4.1`, `gpt-4.1-mini`, `text-embedding-3-large`) and by agent (Orchestrator vs. specialists). Phase 1 sources real numbers from the Foundry usage callbacks; Phase 0.5 ships realistic sample data so the layout is locked.

**Help & troubleshooting page.** Covers the operational pitfalls users hit when working with this app:

- "Sign-in loops" → MSAL redirect URI mismatch — how to verify in App Registration.
- "403 from `/api/runs`" → missing RBAC role on App Service MI (Azure AI User, Search Index Reader/Contributor).
- "Quota exceeded creating Foundry deployment" → check `azure-quotas` view, request increase, or fall back to `gpt-4.1-mini`.
- "Region not available" → swap between the two supported pairings (`swedencentral` / `westeurope` or `canadacentral` / `centralus`).
- "Run stuck in `pending`" → check App Insights traces (`operation_Id == runId`), App Service `/health/ready`.
- "Cost suddenly spiked" → enable the daily budget alert in the Azure portal and tighten the Foundry max-tokens-per-run cap.
- "Diagram failed to parse" → confirm Document Intelligence is in the same region as the storage account, retry, then fall back to prose intake.

The page also links out to the relevant Microsoft Learn docs for each.

**Dependency hygiene.** Phase 0.5 deliberately keeps `web/package.json` slim: only Next, React, Tailwind, and `react-dropzone`. MSAL / Excalidraw / React Flow land in Phase 1 alongside the API client and auth context — they currently break the build under React 19 without `--legacy-peer-deps` and we don't want that landmine in `npm ci`.

---

## Current status

✅ **Phase 0 — Foundation** complete. Bicep modules build clean, .NET 10 solution builds 0/0, KB indexer compiles, Next.js shell scaffolded, CI workflows in place, initial commit on `main`.

🚧 **Phase 0.5 — Frontend pages + plan refresh** in progress. Adding `/translate`, `/dashboard`, `/runs/[id]`, `/help`, shared layout, and per-run cost surfaces.

⏭ **Phase 1 — Agent wiring** queued. Orchestrator + 9 specialists registered, first ingester implementations, live API endpoints, MSAL auth, real per-run cost hookup.

