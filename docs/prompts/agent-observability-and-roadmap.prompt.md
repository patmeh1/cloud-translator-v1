# Prompt — Agent observability & roadmap

Reusable prompt for adding (or refreshing) the "show me the agents at work +
who's missing" experience on any agent-driven product surface. Originally
authored for **Cloud Translator v1** (cross-cloud → Azure migration assistant).

---

## When to use

Use this prompt whenever a product:

- runs **multiple agents** behind a single user-facing operation, AND
- the user (or buyer / executive sponsor / hackathon judge) needs to **see
  the work happening** — not just the final artifact.

Common triggers:

> "Also show how each agent is running and what each agent is working on
> and that multiple agents are now talking to each other. What other focused
> agents can be added, create a prompt for all of this?"

---

## The prompt (copy-paste into the agent)

```
Add a first-class "agent observability + roadmap" experience to this product.

On every run produced by the orchestrator, surface THREE things in the UI in
this order, immediately after the executive summary and before the raw
artifacts:

1. **Per-agent activity (swimlane).**
   - For every agent that participated, show: agent name, one-line role,
     status (pending | running | completed | skipped | failed), current
     step, a short output snippet, duration, tokens (in+out), and $ cost.
   - Status pills must be color-coded: completed=green, running=amber-pulse,
     failed=rose, skipped=zinc, pending=sky.
   - Sort the swimlane by start time so the work reads chronologically.

2. **Agent-to-agent conversation (message log).**
   - A chronological numbered list of every message exchanged between
     agents during the run.
   - Each row: sequence #, from → to, kind chip (request, response,
     handoff, broadcast, question, answer, critique), topic line, summary,
     optional refId mono-pill.
   - When `to == "*"`, render it as "all agents" (broadcast) — never leak
     the literal asterisk.
   - The conversation must include at least one request, one response, one
     handoff, one question/answer pair, and one broadcast so the user can
     see the full collaboration vocabulary at a glance.

3. **Roadmap of focused agents to add next.**
   - A card grid of proposed specialist agents that would harden the
     output for this exact workload.
   - Each card: name, role, "why we want it" rationale, priority (1–5
     stars), inputs (badges), outputs (badges), depends-on (badges),
     status (proposed | planned | inProgress), and a disabled "Add to
     pipeline" CTA.
   - Sort by priority descending.
   - Tailor at least 2–3 entries to the run's source context (e.g. AWS
     IAM roles, GCP VPC peering) so the roadmap feels bespoke, not
     generic.

### Wire-shape contract

The orchestrator must emit (camelCase on the wire, lowercase enum strings):

- `agentTopology`: `{ startedAt, completedAt, totalDurationMs, activities[], messages[] }`
- `activities[]`: `{ agent, role, status, currentStep, startedAt?,
  completedAt?, durationMs?, inputTokens?, outputTokens?, costUsd?,
  output?, inputs[], outputs[] }`
- `messages[]`: `{ sequence, at, from, to, kind, topic, summary, refId? }`
  - `sequence` is 1-based and strictly monotonic.
  - `at` is within `[startedAt, completedAt]`.
  - `from` / `to` are agent names; `to` may also be `"*"` for broadcasts.
- `proposedAgents[]`: `{ name, role, why, status, priority, inputs[],
  outputs[], dependsOn[] }`
  - `priority` ∈ `[1..5]`.

### Backwards-compatibility constraints

- Do NOT extend the fixed `AgentName` enum to add proposed agents. Proposed
  agents are free-form strings — they're a roadmap, not a runtime registry.
- `agentTopology` is OPTIONAL on Run; existing serialization tests asserting
  "null optional fields are omitted" MUST stay green.
- `proposedAgents` defaults to an empty array; do not break the existing
  Run roundtrip test.

### Tests to add (xUnit / equivalent)

1. Topology lists every expected agent with `completed` status and
   non-null `startedAt`, `completedAt`, `durationMs > 0`.
2. Message sequence numbers are 1..N strictly ascending; every `from`/`to`
   resolves to a known agent or `"*"`.
3. The conversation contains at least: 1 request, 1 response, 1 handoff,
   1 question, 1 answer.
4. Proposed agents are non-empty; high-priority entries (e.g.
   FinOpsOptimizer, IdentityMapper, DataMovementPlanner) are present
   with priority 5; every entry has populated inputs+outputs.
5. At least one message in an AWS run mentions "AWS" (and "GCP" for GCP)
   so the conversation feels run-specific.

### Reusable proposed-agent catalog (starting point)

| Agent | Pri | Role |
|---|---|---|
| FinOpsOptimizer | 5 | Continuous cost optimization & rightsizing |
| IdentityMapper | 5 | Source-cloud IAM → Entra ID + RBAC migration |
| DataMovementPlanner | 5 | Source → Azure data cutover & sync strategy |
| ComplianceMapper | 4 | Map workload to ISO/SOC2/HIPAA/PCI controls |
| NetworkBoundaryArchitect | 4 | Source VPC / peering → Azure VNet topology |
| ResilienceAndDRPlanner | 4 | RPO/RTO design + multi-region failover |
| AiRefactorAgent | 4 | Refactor app code to use Azure SDKs idiomatically |
| ObservabilityBridge | 3 | Source dashboards → Azure Monitor + App Insights |
| MigrationWavePlanner | 3 | Slice workloads into safe migration waves |
| CustomerVoiceAgent | 3 | Stakeholder Q&A + decision-log generation |

Customize names and rationale to whatever domain you're in.

### Done means

- Domain types added, build is warning-free.
- All pre-existing tests still pass; 4–5 new tests added and passing.
- TypeScript interfaces mirror the wire shape exactly.
- UI renders the three sections in a polished, sales-ready layout
  (not a debug dump).
- The reusable prompt file lives at
  `docs/prompts/agent-observability-and-roadmap.prompt.md`.
- A smoke test (`curl POST /api/runs ...`) returns the new fields.
```

---

## Why this prompt exists

Multi-agent systems collapse all the interesting work into a single output
artifact. Buyers and judges can't tell whether they're looking at one big
model call or ten coordinated specialists. This prompt fixes that by making
the **work itself** legible:

- **Swimlane** = "look how much parallel specialist work happens per run"
- **Conversation** = "look how the agents actually collaborate"
- **Roadmap** = "look how easily we extend the system with more specialists"

Together they turn an opaque pipeline into a sales demo.
