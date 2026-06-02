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

## Sample inputs (Phase 0.5)

Four curated samples live under [samples/](../samples/README.md) so reviewers can exercise the pipeline without authoring an architecture from scratch. They double as Phase 1 regression fixtures and Phase 2 eval seeds.

| Sample | Source cloud | File | Format | Lines up with |
|---|---|---|---|---|
| 3-tier web app | AWS | [samples/aws/3-tier-webapp.tf](../samples/aws/3-tier-webapp.tf) | Terraform | `run_01HXYZ7K3M2QA8` |
| Serverless orders API | AWS | [samples/aws/serverless-api.tf](../samples/aws/serverless-api.tf) | Terraform | `run_01HXX8N4Q9L7DM` |
| Streaming data pipeline | GCP | [samples/gcp/data-pipeline.tf](../samples/gcp/data-pipeline.tf) | Terraform | `run_01HXY9P3R7K2BC` |
| GKE checkout microservice | GCP | [samples/gcp/gke-cluster.yaml](../samples/gcp/gke-cluster.yaml) | Kubernetes YAML | `run_01HXV2C7B6F3GH` |

The `/translate` page surfaces a **Try a sample** picker that loads the prose form, default source cloud, and target region for each sample, and the `/runs/[id]` page now renders a **Source artifact** panel showing what was originally submitted. The metadata + prose are duplicated into [web/app/_data/samples.ts](../web/app/_data/samples.ts) so the static export works without any runtime fetch.

---

## Phase 1.0 — Backend wiring (in-memory)

Phase 1.0 lands the first end-to-end backend slice without touching Foundry or Cosmos. The goal is a real REST surface the frontend can hit, with a deterministic stub for the orchestrator, real domain models, the first non-stub KB ingester, and full unit test coverage — so Phase 1.1+ can replace one component at a time without breaking the contract.

**What shipped:**

- **Domain (`api/CloudTranslator.Domain`).** Records for `Run`, `SourceArtifact`, `MappingRow`, `WafFindings`, `CostBreakdownEntry`, `CostSummary`, and `RunRequest`. Five enums (`SourceCloud`, `RunStatus`, `SourceArtifactKind`, `MappingLayer`, `CostBreakdownKind`). `RunJsonOptions.CreateDefault()` returns a JSON profile (camelCase + `JsonStringEnumConverter(JsonNamingPolicy.CamelCase)` + null-omission) so wire shape exactly matches the TypeScript `Run` interface in `web/app/_data/runs.ts`.
- **Memory (`api/CloudTranslator.Memory`).** `IRunStore` interface and `InMemoryRunStore` (concurrent-dictionary backed, thread-safe). Pre-seeded from `RunSeedData.Build()` with the same four demo runs the frontend ships, so the dashboard renders identically whether `NEXT_PUBLIC_API_BASE_URL` is set or not. Phase 1.1 swaps this for a Cosmos-backed implementation behind the same interface.
- **Agents (`api/CloudTranslator.Agents`).** `IRunOrchestrator` interface and `StubRunOrchestrator` — a deterministic implementation that validates input, computes the intermediate cloud (AWS↔GCP), synthesizes a title, generates a 5-row mapping table, and stamps a placeholder cost/WAF/IaC summary. Constructor accepts an injectable `TimeProvider` for test determinism. Phase 1.1 replaces it with `FoundryRunOrchestrator` calling the real agent topology.
- **API (`api/CloudTranslator.Api`).** Wired DI registers both `IRunStore` and `IRunOrchestrator` as singletons. New `RunEndpoints` module exposes:
  - `GET  /api/runs` — list all runs (newest first).
  - `GET  /api/runs/{id}` — fetch a single run (200 or 404).
  - `POST /api/runs` — create a run (201 + `Location` header, 400 on bad input).
  JSON config is shared with the domain layer via `RunJsonOptions.CreateDefault()` so server-side serialization matches the frontend types byte-for-byte.
- **First real ingester (`kb/indexer/Ingesters/AzureRegionsIngester.cs`).** Curated catalog of 30 Azure regions plus 4 geography summary docs. Every doc carries `Cloud="azure"` + `Category="region"` + pairing/availability-zone notes + tags for downstream filtering. Zero external network calls at indexing time. Phase 1.1 adds the AWS and GCP region catalogs alongside.
- **Tests (`api/CloudTranslator.Tests`).** 24 xUnit tests across 5 files: `InMemoryRunStoreTests`, `StubRunOrchestratorTests`, `AgentPromptsTests`, `RunSerializationTests`, `AzureRegionsIngesterTests`. All green; verifies wire-shape contract, mapping branching, ID generation, store concurrency semantics, ingester catalog completeness, and roundtrip JSON serialization.
- **Frontend API client (`web/app/_lib/api.ts`).** Typed wrapper around `fetch` exposing `apiBase()`, `isApiConfigured()`, `fetchVersion()`, `fetchRuns()`, `fetchRun(id)`, `createRun(req)`. Re-exports the existing `Run` types from `_data/runs.ts` so there's one source of truth for the shape. `ApiError` distinguishes 404 from transport errors.
- **`ApiStatusBadge`** (`web/app/_components/ApiStatusBadge.tsx`). Client-only pill in the site nav that reads "API: mock" by default and flips to "API: live" or "API: down" on mount when `NEXT_PUBLIC_API_BASE_URL` is configured. Probes `/api/version` once on mount — no polling. The badge is the visible contract between the static-export mock state and the live backend.

**Out of scope for Phase 1.0 (intentionally deferred to 1.1+):**

- Real Foundry agent calls — `StubRunOrchestrator` returns synthetic output.
- Cosmos persistence — `InMemoryRunStore` resets on every process restart.
- MSAL auth on the frontend, JWT validation on the backend.
- Client-side hydration of the dashboard / run detail pages — static export still wins; the badge tells you whether live data is reachable.
- The remaining 22 KB ingesters (AWS regions, GCP regions, AWS↔Azure service map, GCP↔Azure service map, Cosmos vs DynamoDB vs Firestore comparisons, WAF pillar notes, pricing notes, network topology mappings, identity mappings, observability mappings, …).
- Real per-run cost metering — `Cost` field is zeroed; Phase 1.1 pulls actuals from the Foundry usage callbacks.

**Verified:** `dotnet build api/CloudTranslator.slnx --configuration Release /warnaserror` → 0/0; `dotnet test --no-build` → 24/24 passing; `npm run typecheck && lint && build` → clean, 11 static pages still generated.

---

## Current status

✅ **Phase 0 — Foundation** complete. Bicep modules build clean, .NET 10 solution builds 0/0, KB indexer compiles, Next.js shell scaffolded, CI workflows in place, initial commit on `main`.

✅ **Phase 0.5 — Frontend pages + sample inputs** complete. Translate / Dashboard / Run detail / Help routes ship with seeded mock data; 4 curated samples wired into the form picker.

✅ **Phase 1.0 — Backend wiring (in-memory)** complete. Real `/api/runs` surface, deterministic stub orchestrator, in-memory store seeded to match frontend, first non-stub ingester (Azure regions), frontend API client + status badge, 24 unit tests green.

🚧 **Phase 1.1 — Foundry agents + Cosmos persistence** queued. Replace `StubRunOrchestrator` with `FoundryRunOrchestrator` (10-agent topology), swap `InMemoryRunStore` for `CosmosRunStore`, add MSAL auth + JWT validation, hydrate frontend pages via the API client, real per-run cost metering.

