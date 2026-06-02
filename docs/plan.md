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

## Current status

🚧 **Phase 0 — Foundation** in progress. Bicep modules + .NET solution + Next.js shell + KB indexer skeleton being scaffolded.
