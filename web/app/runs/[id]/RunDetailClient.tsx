"use client";

import Link from "next/link";
import { useCallback, useEffect, useRef, useState } from "react";
import {
  formatNumber,
  formatUsd,
  statusBadgeClasses,
  type AgentActivity,
  type AgentMessage,
  type AgentMessageKind,
  type AgentTopology,
  type AzureSalesPitch,
  type ConfidenceBand,
  type LearnResource,
  type LearnResourceKind,
  type MigrationConfidence,
  type ProposedAgent,
  type Run,
  type SalesCategory,
} from "../../_data/runs";
import {
  fetchRun,
  isApiConfigured,
  runDownloadUrl,
  type RunArtifactKind,
} from "../../_lib/api";
import { CodeTabs } from "./CodeTabs";
import { MermaidDiagram } from "./MermaidDiagram";
import { VisioMcpPanel } from "./VisioMcpPanel";

interface Props {
  runId: string;
  /** Mock data from the static seed list, if this id was pre-seeded. */
  initialRun: Run | null;
}

const POLL_INTERVAL_MS = 5_000;
const ACTIVE_STATUSES = new Set(["pending", "running"]);

/**
 * Client-side shell for the run detail page. Renders the initial mock (if any)
 * synchronously, then — when the API is configured — hydrates from
 * `/api/runs/{id}`, auto-refreshes while the run is still active, and exposes
 * download buttons for the generated Bicep / Terraform / Mermaid artifacts.
 *
 * Auto-refresh stops automatically once the run reaches `completed` or
 * `failed`. Users can toggle it off, force a manual refresh, and watch the
 * next-poll countdown in the toolbar.
 */
export function RunDetailClient({ runId, initialRun }: Props) {
  const [run, setRun] = useState<Run | null>(initialRun);
  const [loading, setLoading] = useState<boolean>(
    initialRun === null && isApiConfigured(),
  );
  const [error, setError] = useState<string | null>(null);
  const [autoRefresh, setAutoRefresh] = useState<boolean>(true);
  const [secondsUntilRefresh, setSecondsUntilRefresh] = useState<number>(
    POLL_INTERVAL_MS / 1000,
  );
  const [lastRefreshedAt, setLastRefreshedAt] = useState<Date | null>(null);
  const apiOn = isApiConfigured();
  const isActive = run ? ACTIVE_STATUSES.has(run.status) : false;
  // The poll loop only runs when we have a live API AND (a) the run is still
  // active OR (b) we have no run yet (still waiting for first hydration).
  const shouldPoll = apiOn && autoRefresh && (run === null || isActive);

  const reload = useCallback(async () => {
    if (!apiOn) return;
    setLoading(true);
    setError(null);
    try {
      const fresh = await fetchRun(runId);
      if (fresh) {
        setRun(fresh);
      } else if (initialRun === null) {
        setError(`Run ${runId} not found.`);
      }
      setLastRefreshedAt(new Date());
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    } finally {
      setLoading(false);
    }
  }, [apiOn, runId, initialRun]);

  // Initial hydration when the API is on. Runs once on mount; the polling
  // loop below handles subsequent refreshes.
  const didInitialFetch = useRef(false);
  useEffect(() => {
    if (!apiOn || didInitialFetch.current) return;
    didInitialFetch.current = true;
    reload();
  }, [apiOn, reload]);

  // Polling + countdown. We track an absolute deadline timestamp in a closure
  // and let a single 500ms tick both drive the countdown display and trigger
  // the refetch at zero — keeping all setState calls inside the interval
  // callback (react-hooks/set-state-in-effect compliant).
  useEffect(() => {
    if (!shouldPoll) return;
    let deadline = Date.now() + POLL_INTERVAL_MS;
    const handle = window.setInterval(() => {
      const remaining = Math.max(
        0,
        Math.ceil((deadline - Date.now()) / 1000),
      );
      if (remaining <= 0) {
        void reload();
        deadline = Date.now() + POLL_INTERVAL_MS;
        setSecondsUntilRefresh(POLL_INTERVAL_MS / 1000);
      } else {
        setSecondsUntilRefresh(remaining);
      }
    }, 500);
    return () => window.clearInterval(handle);
  }, [shouldPoll, reload]);

  // No mock + no API + no run = genuine 404.
  if (!run && !apiOn && !loading) {
    return (
      <div className="mx-auto w-full max-w-6xl px-6 py-12">
        <Link
          href="/dashboard"
          className="text-sm text-zinc-500 hover:underline"
        >
          ← Back to dashboard
        </Link>
        <h1 className="mt-6 text-2xl font-semibold">Run not found</h1>
        <p className="mt-2 text-sm text-zinc-500">
          No mock seeded for{" "}
          <code className="font-mono">{runId}</code> and no live API
          configured.
        </p>
      </div>
    );
  }

  // First-load skeleton while the API hydrates an unseen id.
  if (!run && loading) {
    return (
      <div className="mx-auto w-full max-w-6xl px-6 py-12">
        <Link
          href="/dashboard"
          className="text-sm text-zinc-500 hover:underline"
        >
          ← Back to dashboard
        </Link>
        <p className="mt-6 text-sm text-zinc-500">Loading run {runId}…</p>
      </div>
    );
  }

  // After the loading check we either have `run` or we returned the not-found
  // shell above; guard against TS narrowing edge case.
  if (!run) {
    return (
      <div className="mx-auto w-full max-w-6xl px-6 py-12">
        <Link
          href="/dashboard"
          className="text-sm text-zinc-500 hover:underline"
        >
          ← Back to dashboard
        </Link>
        <h1 className="mt-6 text-2xl font-semibold">Run not found</h1>
        {error && (
          <p className="mt-2 text-sm text-rose-600 dark:text-rose-400">
            {error}
          </p>
        )}
      </div>
    );
  }

  return (
    <div className="mx-auto w-full max-w-6xl px-6 py-12">
      {/* Header */}
      <div className="mb-2">
        <Link
          href="/dashboard"
          className="text-sm text-zinc-500 hover:underline"
        >
          ← Back to dashboard
        </Link>
      </div>
      <header className="mb-6 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-3xl font-semibold tracking-tight">{run.title}</h1>
          <p className="mt-1 font-mono text-xs text-zinc-500">{run.id}</p>
        </div>
        <div className="flex items-center gap-3">
          <span
            className={`inline-block rounded-full px-3 py-1 text-xs font-medium ${statusBadgeClasses(run.status)}`}
          >
            {run.status}
          </span>
          <span className="text-sm text-zinc-500">
            {new Date(run.createdAt).toLocaleString()}
          </span>
        </div>
      </header>

      {/* Refresh toolbar — only meaningful when API is live */}
      {apiOn && (
        <RefreshToolbar
          isActive={isActive}
          loading={loading}
          autoRefresh={autoRefresh}
          onToggleAutoRefresh={() => setAutoRefresh((v) => !v)}
          secondsUntilRefresh={secondsUntilRefresh}
          onRefreshNow={() => void reload()}
          lastRefreshedAt={lastRefreshedAt}
          error={error}
        />
      )}

      {/* Download bar — Bicep / Terraform / Mermaid */}
      <DownloadBar run={run} />

      {/* Path — direct source → Azure. The orchestrator still records an
          intermediate cloud internally for the Azure Specialist's reasoning
          notes, but the user-facing path is the actual migration: source → Azure. */}
      <div className="mb-8 mt-6 flex items-center gap-3 rounded-xl border border-zinc-200 bg-white px-4 py-3 text-sm dark:border-zinc-800 dark:bg-zinc-950">
        <PathBadge label={run.sourceCloud.toUpperCase()} kind="source" />
        <Arrow />
        <PathBadge label="Azure" kind="target" />
      </div>

      {/* Business context — only when the submitter shared it. Surfaces the
          "why" of the migration so reviewers can see what outcome the rest of
          the run is being judged against. */}
      {(run.businessUseCase || run.businessGoal) && (
        <section className="mb-8 rounded-2xl border border-indigo-200 bg-indigo-50/60 p-5 dark:border-indigo-900/40 dark:bg-indigo-950/30">
          <h2 className="text-xs font-semibold uppercase tracking-wide text-indigo-700 dark:text-indigo-300">
            Business context
          </h2>
          <div className="mt-3 grid grid-cols-1 gap-4 md:grid-cols-2">
            {run.businessUseCase && (
              <div>
                <p className="text-[0.7rem] font-semibold uppercase tracking-wide text-indigo-600/80 dark:text-indigo-400/80">
                  Use case
                </p>
                <p className="mt-1 text-sm text-indigo-950 dark:text-indigo-100">
                  {run.businessUseCase}
                </p>
              </div>
            )}
            {run.businessGoal && (
              <div>
                <p className="text-[0.7rem] font-semibold uppercase tracking-wide text-indigo-600/80 dark:text-indigo-400/80">
                  Goal
                </p>
                <p className="mt-1 text-sm text-indigo-950 dark:text-indigo-100">
                  {run.businessGoal}
                </p>
              </div>
            )}
          </div>
        </section>
      )}

      {/* Azure sales pitch + confidence — the headline value the run delivers. */}
      {(run.sales || run.confidence) && (
        <SalesPitchAndConfidence
          sales={run.sales}
          confidence={run.confidence}
          sourceCloud={run.sourceCloud}
        />
      )}

      {/* Two-column main */}
      <div className="grid grid-cols-1 gap-8 lg:grid-cols-[2fr_1fr]">
        <div className="space-y-8">
          {/* Source artifact */}
          <section>
            <h2 className="mb-3 text-lg font-semibold tracking-tight">
              Source artifact
            </h2>
            <div className="overflow-hidden rounded-xl border border-zinc-200 bg-white dark:border-zinc-800 dark:bg-zinc-950">
              <div className="flex items-center justify-between border-b border-zinc-200 bg-zinc-50 px-4 py-2 text-xs dark:border-zinc-800 dark:bg-zinc-900">
                <div className="flex items-center gap-2">
                  <span className="rounded bg-zinc-200 px-1.5 py-0.5 font-mono text-[10px] uppercase tracking-wider text-zinc-700 dark:bg-zinc-800 dark:text-zinc-300">
                    {run.sourceArtifact.kind}
                  </span>
                  <span className="font-mono text-zinc-700 dark:text-zinc-300">
                    {run.sourceArtifact.name}
                  </span>
                </div>
                {run.sourceArtifact.sourcePath && (
                  <span className="font-mono text-zinc-500">
                    {run.sourceArtifact.sourcePath}
                  </span>
                )}
              </div>
              {run.sourceArtifact.prose && (
                <p className="border-b border-zinc-200 px-4 py-3 text-sm leading-6 text-zinc-700 dark:border-zinc-800 dark:text-zinc-300">
                  {run.sourceArtifact.prose}
                </p>
              )}
              {run.sourceArtifact.excerpt && (
                <pre className="overflow-x-auto p-4 text-xs leading-6">
                  <code className="font-mono">
                    {run.sourceArtifact.excerpt}
                  </code>
                </pre>
              )}
            </div>
          </section>

          {/* Diagram summary */}
          <section>
            <h2 className="mb-3 text-lg font-semibold tracking-tight">
              Azure target architecture
            </h2>
            <div className="rounded-xl border border-zinc-200 bg-white p-6 dark:border-zinc-800 dark:bg-zinc-950">
              {run.diagramMermaid ? (
                <pre className="mb-4 overflow-x-auto rounded-lg bg-zinc-50 p-4 text-[11px] leading-5 dark:bg-zinc-900">
                  <code className="font-mono text-zinc-700 dark:text-zinc-300">
                    {run.diagramMermaid}
                  </code>
                </pre>
              ) : (
                <div className="mb-4 flex h-48 items-center justify-center rounded-lg bg-gradient-to-br from-blue-50 via-indigo-50 to-purple-50 text-sm text-zinc-500 dark:from-blue-950/50 dark:via-indigo-950/50 dark:to-purple-950/50">
                  Diagram preview · Excalidraw embed in Phase 1.1
                </div>
              )}
              <p className="text-sm leading-6 text-zinc-700 dark:text-zinc-300">
                {run.diagramSummary ||
                  "Diagram will appear here once the run completes."}
              </p>
              {run.diagramMermaid && (
                <p className="mt-3 text-xs text-zinc-500">
                  Tip: paste the Mermaid source into{" "}
                  <a
                    href="https://mermaid.live"
                    target="_blank"
                    rel="noreferrer"
                    className="underline underline-offset-2"
                  >
                    mermaid.live
                  </a>{" "}
                  to render it, or use the <em>Download .mmd</em> button above.
                </p>
              )}
            </div>
          </section>

          {/* Translated architecture diagram (Mermaid) */}
          {run.diagramMermaid && run.diagramMermaid.trim().length > 0 && (
            <section>
              <h2 className="mb-1 text-lg font-semibold tracking-tight">
                Translated Azure architecture
              </h2>
              <p className="mb-3 text-sm text-zinc-500">
                Auto-rendered from the Mermaid graph emitted by the
                Architecture agent.
              </p>
              <MermaidDiagram
                source={run.diagramMermaid}
                summary={run.diagramSummary}
              />
            </section>
          )}

          {/* VisioMcpAgent output — Azure-icon-bound spec for the Visio MCP extension */}
          {run.visioSpec && (
            <VisioMcpPanel
              runId={run.id}
              spec={run.visioSpec}
              downloadUrl={runDownloadUrl(run.id, "visio-spec")}
            />
          )}

          {/* Mapping table */}
          <section>
            <h2 className="mb-3 text-lg font-semibold tracking-tight">
              Service mapping
            </h2>
            {run.mapping.length === 0 ? (
              <EmptyCard text="Mapping is generated once the Mapping agent finishes." />
            ) : (
              <div className="overflow-hidden rounded-xl border border-zinc-200 bg-white dark:border-zinc-800 dark:bg-zinc-950">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-zinc-200 bg-zinc-50 text-xs uppercase tracking-wide text-zinc-500 dark:border-zinc-800 dark:bg-zinc-900">
                    <tr>
                      <th className="px-4 py-3 font-medium">Layer</th>
                      <th className="px-4 py-3 font-medium">
                        {run.sourceCloud.toUpperCase()} service
                      </th>
                      <th className="px-4 py-3 font-medium">Azure equivalent</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-zinc-200 dark:divide-zinc-800">
                    {run.mapping.map((row, i) => (
                      <tr key={i} className="align-top">
                        <td className="px-4 py-3 text-xs uppercase tracking-wide text-zinc-500">
                          {row.layer}
                        </td>
                        <td className="px-4 py-3">{row.source}</td>
                        <td className="px-4 py-3">
                          <div className="font-medium">{row.azure}</div>
                          {row.notes && (
                            <div className="mt-1 text-xs text-zinc-500">
                              {row.notes}
                            </div>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          {/* IaC tabs */}
          <section>
            <h2 className="mb-3 text-lg font-semibold tracking-tight">
              Generated IaC
            </h2>
            <CodeTabs bicep={run.bicep} terraform={run.terraform} />
          </section>

          {/* WAF */}
          <section>
            <h2 className="mb-3 text-lg font-semibold tracking-tight">
              Well-Architected review
            </h2>
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <WafCard title="Reliability" items={run.waf.reliability} />
              <WafCard title="Security" items={run.waf.security} />
              <WafCard title="Cost optimization" items={run.waf.cost} />
              <WafCard
                title="Operational excellence"
                items={run.waf.operations}
              />
              <WafCard
                title="Performance efficiency"
                items={run.waf.performanceEfficiency}
              />
            </div>
          </section>

          {/* Learn resources — customized to source cloud + mapping layers */}
          {run.learnResources && run.learnResources.length > 0 && (
            <section>
              <h2 className="mb-1 text-lg font-semibold tracking-tight">
                Learn resources
              </h2>
              <p className="mb-3 text-sm text-zinc-500">
                Curated Microsoft Learn pointers tailored to a{" "}
                {run.sourceCloud.toUpperCase()} → Azure move and the services in
                this run&apos;s mapping.
              </p>
              <ul className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                {run.learnResources.map((res) => (
                  <LearnResourceCard key={res.url} resource={res} />
                ))}
              </ul>
            </section>
          )}

          {/* Agent topology — per-agent swimlane + conversation log */}
          {run.agentTopology && (
            <AgentTopologySection topology={run.agentTopology} />
          )}

          {/* Roadmap of focused agents we could add next */}
          {run.proposedAgents && run.proposedAgents.length > 0 && (
            <ProposedAgentsSection agents={run.proposedAgents} />
          )}
        </div>

        {/* Sidebar: cost */}
        <aside className="space-y-6">
          <section className="rounded-xl border border-zinc-200 bg-white p-5 dark:border-zinc-800 dark:bg-zinc-950">
            <h2 className="text-sm font-semibold uppercase tracking-wide text-zinc-500">
              Cost
            </h2>
            <div className="mt-3 text-3xl font-semibold">
              {formatUsd(run.cost.totalUsd)}
            </div>
            <dl className="mt-4 space-y-2 text-sm">
              <CostRow label="Model" value={formatUsd(run.cost.modelCostUsd)} />
              <CostRow
                label="AI Search"
                value={formatUsd(run.cost.searchCostUsd)}
              />
              <CostRow
                label="Tokens in"
                value={formatNumber(run.cost.inputTokens)}
              />
              <CostRow
                label="Tokens out"
                value={formatNumber(run.cost.outputTokens)}
              />
              <CostRow
                label="Embedding tokens"
                value={formatNumber(run.cost.embeddingTokens)}
              />
              <CostRow
                label="Search queries"
                value={formatNumber(run.cost.searchQueries)}
              />
            </dl>
          </section>

          {run.cost.byModel.length > 0 && (
            <section className="rounded-xl border border-zinc-200 bg-white p-5 dark:border-zinc-800 dark:bg-zinc-950">
              <h2 className="text-sm font-semibold uppercase tracking-wide text-zinc-500">
                By model
              </h2>
              <ul className="mt-3 space-y-2 text-sm">
                {run.cost.byModel.map((m) => (
                  <li
                    key={m.label}
                    className="flex items-baseline justify-between gap-2"
                  >
                    <span className="font-medium">{m.label}</span>
                    <span className="font-mono text-zinc-500">
                      {formatUsd(m.usd)}
                    </span>
                  </li>
                ))}
              </ul>
            </section>
          )}

          {run.cost.byAgent.length > 0 && (
            <section className="rounded-xl border border-zinc-200 bg-white p-5 dark:border-zinc-800 dark:bg-zinc-950">
              <h2 className="text-sm font-semibold uppercase tracking-wide text-zinc-500">
                By agent
              </h2>
              <ul className="mt-3 space-y-2 text-sm">
                {run.cost.byAgent.map((a) => (
                  <li
                    key={a.label}
                    className="flex items-baseline justify-between gap-2"
                  >
                    <span>{a.label}</span>
                    <span className="font-mono text-zinc-500">
                      {formatUsd(a.usd)}
                    </span>
                  </li>
                ))}
              </ul>
            </section>
          )}
        </aside>
      </div>
    </div>
  );
}

// ---- Sub-components ----------------------------------------------------------

function RefreshToolbar({
  isActive,
  loading,
  autoRefresh,
  onToggleAutoRefresh,
  secondsUntilRefresh,
  onRefreshNow,
  lastRefreshedAt,
  error,
}: {
  isActive: boolean;
  loading: boolean;
  autoRefresh: boolean;
  onToggleAutoRefresh: () => void;
  secondsUntilRefresh: number;
  onRefreshNow: () => void;
  lastRefreshedAt: Date | null;
  error: string | null;
}) {
  return (
    <div className="mb-3 flex flex-wrap items-center gap-3 rounded-xl border border-zinc-200 bg-white px-4 py-2 text-xs dark:border-zinc-800 dark:bg-zinc-950">
      <button
        type="button"
        onClick={onRefreshNow}
        disabled={loading}
        className="inline-flex items-center gap-1.5 rounded-full bg-zinc-900 px-3 py-1 text-[11px] font-medium text-white transition-colors hover:bg-zinc-700 disabled:cursor-wait disabled:opacity-50 dark:bg-zinc-100 dark:text-zinc-900 dark:hover:bg-zinc-300"
      >
        <RefreshIcon spinning={loading} />
        {loading ? "Refreshing…" : "Refresh now"}
      </button>
      <label className="inline-flex items-center gap-2 text-zinc-600 dark:text-zinc-400">
        <input
          type="checkbox"
          checked={autoRefresh}
          onChange={onToggleAutoRefresh}
          className="h-3.5 w-3.5 accent-zinc-900 dark:accent-zinc-100"
        />
        Auto-refresh
      </label>
      {isActive && autoRefresh && (
        <span className="font-mono text-zinc-500">
          next in {secondsUntilRefresh}s
        </span>
      )}
      {!isActive && (
        <span className="text-zinc-500">
          Run is final · auto-refresh paused
        </span>
      )}
      {lastRefreshedAt && (
        <span className="ml-auto text-zinc-500">
          Last refreshed {lastRefreshedAt.toLocaleTimeString()}
        </span>
      )}
      {error && (
        <span className="ml-auto text-rose-600 dark:text-rose-400">
          {error}
        </span>
      )}
    </div>
  );
}

function DownloadBar({ run }: { run: Run }) {
  const items: {
    kind: RunArtifactKind;
    label: string;
    filename: string;
    content: string;
  }[] = [
    {
      kind: "bicep",
      label: "Download .bicep",
      filename: `${run.id}.bicep`,
      content: run.bicep,
    },
    {
      kind: "terraform",
      label: "Download .tf",
      filename: `${run.id}.tf`,
      content: run.terraform,
    },
    {
      kind: "diagram",
      label: "Download .mmd",
      filename: `${run.id}.mmd`,
      content: run.diagramMermaid ?? "",
    },
  ];

  return (
    <div className="flex flex-wrap items-center gap-2">
      {items.map((item) => (
        <DownloadButton
          key={item.kind}
          runId={run.id}
          kind={item.kind}
          label={item.label}
          filename={item.filename}
          content={item.content}
        />
      ))}
    </div>
  );
}

function DownloadButton({
  runId,
  kind,
  label,
  filename,
  content,
}: {
  runId: string;
  kind: RunArtifactKind;
  label: string;
  filename: string;
  content: string;
}) {
  const liveUrl = runDownloadUrl(runId, kind);
  const disabled = !liveUrl && content.trim().length === 0;

  // Live API path: real <a download> linking to the API endpoint — the browser
  // streams it directly with no React state involved.
  if (liveUrl) {
    return (
      <a
        href={liveUrl}
        download={filename}
        className="inline-flex items-center gap-1.5 rounded-full border border-zinc-300 bg-white px-3 py-1.5 text-xs font-medium text-zinc-700 transition-colors hover:bg-zinc-50 dark:border-zinc-700 dark:bg-zinc-950 dark:text-zinc-200 dark:hover:bg-zinc-900"
      >
        <DownloadIcon /> {label}
      </a>
    );
  }

  // Fallback: build a Blob from the inline mock content so users get something
  // even when the API isn't configured.
  return (
    <button
      type="button"
      disabled={disabled}
      onClick={() => {
        const blob = new Blob([content], { type: "text/plain;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
      }}
      className="inline-flex items-center gap-1.5 rounded-full border border-zinc-300 bg-white px-3 py-1.5 text-xs font-medium text-zinc-700 transition-colors hover:bg-zinc-50 disabled:cursor-not-allowed disabled:opacity-50 dark:border-zinc-700 dark:bg-zinc-950 dark:text-zinc-200 dark:hover:bg-zinc-900"
    >
      <DownloadIcon /> {label}
    </button>
  );
}

function SalesPitchAndConfidence({
  sales,
  confidence,
  sourceCloud,
}: {
  sales?: AzureSalesPitch;
  confidence?: MigrationConfidence;
  sourceCloud: string;
}) {
  return (
    <section className="mb-10">
      <div className="overflow-hidden rounded-2xl border border-sky-200/70 bg-gradient-to-br from-sky-50 via-white to-indigo-50 shadow-sm dark:border-sky-900/40 dark:from-sky-950/40 dark:via-zinc-950 dark:to-indigo-950/30">
        <div className="grid grid-cols-1 gap-0 lg:grid-cols-3">
          {/* Left + center: pitch */}
          {sales && (
            <div className="border-b border-sky-200/60 p-6 dark:border-sky-900/40 lg:col-span-2 lg:border-b-0 lg:border-r">
              <div className="mb-2 inline-flex items-center gap-2 rounded-full border border-sky-300/60 bg-white/70 px-3 py-1 text-xs font-medium text-sky-700 backdrop-blur dark:border-sky-700/50 dark:bg-zinc-900/60 dark:text-sky-300">
                Why Azure for {sourceCloud.toUpperCase()} workloads
              </div>
              <h2 className="text-xl font-semibold tracking-tight text-zinc-900 dark:text-zinc-50 sm:text-2xl">
                {sales.headline}
              </h2>
              <p className="mt-2 max-w-3xl text-sm leading-relaxed text-zinc-600 dark:text-zinc-300">
                {sales.summary}
              </p>

              {sales.keyPoints.length > 0 && (
                <ul className="mt-5 grid grid-cols-1 gap-3 sm:grid-cols-2">
                  {sales.keyPoints.map((p) => (
                    <SalesPointCard key={p.title} point={p} />
                  ))}
                </ul>
              )}

              {sales.differentiators.length > 0 && (
                <div className="mt-5 rounded-xl border border-sky-200/70 bg-white/70 p-4 backdrop-blur dark:border-sky-900/40 dark:bg-zinc-950/60">
                  <div className="mb-2 text-xs font-semibold uppercase tracking-wide text-sky-700 dark:text-sky-300">
                    Only on Azure
                  </div>
                  <ul className="space-y-1.5 text-sm text-zinc-700 dark:text-zinc-200">
                    {sales.differentiators.map((d) => (
                      <li key={d} className="flex items-start gap-2">
                        <span className="mt-1 text-sky-500">▸</span>
                        <span>{d}</span>
                      </li>
                    ))}
                  </ul>
                </div>
              )}
            </div>
          )}

          {/* Right: confidence */}
          {confidence && (
            <div className="p-6">
              <ConfidenceGauge confidence={confidence} />
            </div>
          )}
        </div>
      </div>
    </section>
  );
}

function SalesPointCard({ point }: { point: { title: string; detail: string; metric?: string; category: SalesCategory } }) {
  const tone = salesCategoryTone(point.category);
  return (
    <li className={`rounded-xl border bg-white/80 p-3 backdrop-blur transition hover:shadow-sm dark:bg-zinc-950/60 ${tone.border}`}>
      <div className="flex items-start justify-between gap-2">
        <div className="flex items-center gap-2">
          <span className={`flex h-7 w-7 shrink-0 items-center justify-center rounded-lg text-xs font-bold ${tone.badge}`}>
            {tone.glyph}
          </span>
          <div className="text-sm font-semibold text-zinc-900 dark:text-zinc-50">
            {point.title}
          </div>
        </div>
        {point.metric && (
          <span className={`shrink-0 rounded-full px-2 py-0.5 text-[10px] font-semibold ${tone.metric}`}>
            {point.metric}
          </span>
        )}
      </div>
      <p className="mt-1.5 text-xs leading-relaxed text-zinc-600 dark:text-zinc-400">
        {point.detail}
      </p>
    </li>
  );
}

function salesCategoryTone(category: SalesCategory) {
  switch (category) {
    case "value":
      return {
        border: "border-emerald-200 dark:border-emerald-900/50",
        badge: "bg-emerald-100 text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-300",
        metric: "bg-emerald-100 text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-300",
        glyph: "$",
      };
    case "performance":
      return {
        border: "border-amber-200 dark:border-amber-900/50",
        badge: "bg-amber-100 text-amber-700 dark:bg-amber-900/40 dark:text-amber-300",
        metric: "bg-amber-100 text-amber-700 dark:bg-amber-900/40 dark:text-amber-300",
        glyph: "⚡",
      };
    case "security":
      return {
        border: "border-rose-200 dark:border-rose-900/50",
        badge: "bg-rose-100 text-rose-700 dark:bg-rose-900/40 dark:text-rose-300",
        metric: "bg-rose-100 text-rose-700 dark:bg-rose-900/40 dark:text-rose-300",
        glyph: "🛡",
      };
    case "ai":
      return {
        border: "border-violet-200 dark:border-violet-900/50",
        badge: "bg-violet-100 text-violet-700 dark:bg-violet-900/40 dark:text-violet-300",
        metric: "bg-violet-100 text-violet-700 dark:bg-violet-900/40 dark:text-violet-300",
        glyph: "✦",
      };
    case "hybrid":
      return {
        border: "border-sky-200 dark:border-sky-900/50",
        badge: "bg-sky-100 text-sky-700 dark:bg-sky-900/40 dark:text-sky-300",
        metric: "bg-sky-100 text-sky-700 dark:bg-sky-900/40 dark:text-sky-300",
        glyph: "⇄",
      };
    case "ecosystem":
    default:
      return {
        border: "border-indigo-200 dark:border-indigo-900/50",
        badge: "bg-indigo-100 text-indigo-700 dark:bg-indigo-900/40 dark:text-indigo-300",
        metric: "bg-indigo-100 text-indigo-700 dark:bg-indigo-900/40 dark:text-indigo-300",
        glyph: "◆",
      };
  }
}

function ConfidenceGauge({ confidence }: { confidence: MigrationConfidence }) {
  const tone = confidenceBandTone(confidence.band);
  const pct = Math.max(0, Math.min(100, confidence.score));
  return (
    <div>
      <div className="mb-2 text-xs font-semibold uppercase tracking-wide text-zinc-500">
        Migration confidence
      </div>
      <div className="flex items-end gap-3">
        <div className="text-5xl font-bold leading-none tracking-tight text-zinc-900 dark:text-zinc-50">
          {pct}
        </div>
        <div className="pb-1 text-sm text-zinc-500">/ 100</div>
        <span className={`ml-auto rounded-full px-2.5 py-1 text-xs font-semibold ${tone.badge}`}>
          {tone.label}
        </span>
      </div>
      <div className="mt-3 h-2.5 w-full overflow-hidden rounded-full bg-zinc-200 dark:bg-zinc-800">
        <div
          className={`h-full rounded-full transition-all ${tone.bar}`}
          style={{ width: `${pct}%` }}
          aria-label={`Migration confidence ${pct} out of 100`}
        />
      </div>
      <p className="mt-3 text-xs leading-relaxed text-zinc-600 dark:text-zinc-300">
        {confidence.rationale}
      </p>
      {confidence.factors.length > 0 && (
        <ul className="mt-4 space-y-1.5">
          {confidence.factors.map((f, i) => {
            const ft = confidenceFactorTone(f.impact);
            return (
              <li
                key={`${f.label}-${i}`}
                className="flex items-start justify-between gap-3 rounded-lg border border-zinc-200 bg-white/70 px-2.5 py-1.5 text-xs dark:border-zinc-800 dark:bg-zinc-950/60"
              >
                <span className="flex items-center gap-2">
                  <span className={`inline-flex h-4 w-4 items-center justify-center rounded text-[10px] font-bold ${ft.badge}`}>
                    {ft.glyph}
                  </span>
                  <span className="text-zinc-700 dark:text-zinc-200">{f.label}</span>
                </span>
                <span className={`shrink-0 font-mono text-[11px] ${ft.weight}`}>
                  {f.impact === "risk" ? "−" : f.impact === "positive" ? "+" : ""}
                  {f.weight}
                </span>
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}

function confidenceBandTone(band: ConfidenceBand) {
  switch (band) {
    case "veryHigh":
      return {
        label: "Very high",
        badge: "bg-emerald-100 text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-300",
        bar: "bg-emerald-500",
      };
    case "high":
      return {
        label: "High",
        badge: "bg-sky-100 text-sky-700 dark:bg-sky-900/40 dark:text-sky-300",
        bar: "bg-sky-500",
      };
    case "medium":
      return {
        label: "Medium",
        badge: "bg-amber-100 text-amber-700 dark:bg-amber-900/40 dark:text-amber-300",
        bar: "bg-amber-500",
      };
    case "low":
    default:
      return {
        label: "Low",
        badge: "bg-rose-100 text-rose-700 dark:bg-rose-900/40 dark:text-rose-300",
        bar: "bg-rose-500",
      };
  }
}

function confidenceFactorTone(impact: "positive" | "neutral" | "risk") {
  switch (impact) {
    case "positive":
      return {
        glyph: "+",
        badge: "bg-emerald-100 text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-300",
        weight: "text-emerald-700 dark:text-emerald-300",
      };
    case "risk":
      return {
        glyph: "!",
        badge: "bg-rose-100 text-rose-700 dark:bg-rose-900/40 dark:text-rose-300",
        weight: "text-rose-700 dark:text-rose-300",
      };
    case "neutral":
    default:
      return {
        glyph: "•",
        badge: "bg-zinc-200 text-zinc-700 dark:bg-zinc-800 dark:text-zinc-300",
        weight: "text-zinc-600 dark:text-zinc-300",
      };
  }
}

function LearnResourceCard({ resource }: { resource: LearnResource }) {
  return (
    <li className="rounded-xl border border-zinc-200 bg-white p-3 transition hover:border-sky-300 hover:shadow-sm dark:border-zinc-800 dark:bg-zinc-950 dark:hover:border-sky-700">
      <a
        href={resource.url}
        target="_blank"
        rel="noopener noreferrer"
        className="group block"
      >
        <div className="flex items-start justify-between gap-2">
          <div className="text-sm font-semibold text-zinc-900 group-hover:text-sky-700 dark:text-zinc-50 dark:group-hover:text-sky-300">
            {resource.title}
          </div>
          <span className={`shrink-0 rounded-full px-2 py-0.5 text-[10px] font-semibold ${learnKindTone(resource.kind)}`}>
            {learnKindLabel(resource.kind)}
          </span>
        </div>
        {resource.description && (
          <p className="mt-1 text-xs leading-relaxed text-zinc-600 dark:text-zinc-400">
            {resource.description}
          </p>
        )}
        {resource.tags.length > 0 && (
          <div className="mt-2 flex flex-wrap gap-1">
            {resource.tags.map((t) => (
              <span
                key={t}
                className="rounded-md bg-zinc-100 px-1.5 py-0.5 font-mono text-[10px] text-zinc-600 dark:bg-zinc-800 dark:text-zinc-400"
              >
                {t}
              </span>
            ))}
          </div>
        )}
      </a>
    </li>
  );
}

function learnKindLabel(kind: LearnResourceKind): string {
  switch (kind) {
    case "doc":
      return "Doc";
    case "learningPath":
      return "Learning path";
    case "reference":
      return "Reference";
    case "architectureCenter":
      return "Architecture";
    case "tool":
      return "Tool";
    case "sample":
      return "Sample";
    default:
      return kind;
  }
}

function learnKindTone(kind: LearnResourceKind): string {
  switch (kind) {
    case "learningPath":
      return "bg-violet-100 text-violet-700 dark:bg-violet-900/40 dark:text-violet-300";
    case "reference":
      return "bg-indigo-100 text-indigo-700 dark:bg-indigo-900/40 dark:text-indigo-300";
    case "architectureCenter":
      return "bg-sky-100 text-sky-700 dark:bg-sky-900/40 dark:text-sky-300";
    case "tool":
      return "bg-amber-100 text-amber-700 dark:bg-amber-900/40 dark:text-amber-300";
    case "sample":
      return "bg-emerald-100 text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-300";
    case "doc":
    default:
      return "bg-zinc-100 text-zinc-700 dark:bg-zinc-800 dark:text-zinc-300";
  }
}

function RefreshIcon({ spinning }: { spinning: boolean }) {
  return (
    <svg
      width="11"
      height="11"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.5"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={spinning ? "animate-spin" : undefined}
      aria-hidden
    >
      <polyline points="23 4 23 10 17 10" />
      <polyline points="1 20 1 14 7 14" />
      <path d="M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15" />
    </svg>
  );
}

function DownloadIcon() {
  return (
    <svg
      width="11"
      height="11"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.5"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden
    >
      <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
      <polyline points="7 10 12 15 17 10" />
      <line x1="12" y1="15" x2="12" y2="3" />
    </svg>
  );
}

function PathBadge({
  label,
  kind,
}: {
  label: string;
  kind: "source" | "intermediate" | "target";
}) {
  const classes =
    kind === "target"
      ? "bg-blue-100 text-blue-800 dark:bg-blue-950 dark:text-blue-200"
      : kind === "intermediate"
        ? "bg-zinc-100 text-zinc-700 dark:bg-zinc-900 dark:text-zinc-300"
        : "bg-zinc-200 text-zinc-800 dark:bg-zinc-800 dark:text-zinc-100";
  return (
    <span className={`rounded-full px-3 py-1 text-xs font-semibold ${classes}`}>
      {label}
    </span>
  );
}

function Arrow() {
  return <span className="text-zinc-400">→</span>;
}

function EmptyCard({ text }: { text: string }) {
  return (
    <div className="rounded-xl border border-dashed border-zinc-300 bg-white p-6 text-sm text-zinc-500 dark:border-zinc-700 dark:bg-zinc-950">
      {text}
    </div>
  );
}

function WafCard({ title, items }: { title: string; items: string[] }) {
  return (
    <div className="rounded-xl border border-zinc-200 bg-white p-5 dark:border-zinc-800 dark:bg-zinc-950">
      <h3 className="text-sm font-semibold">{title}</h3>
      {items.length === 0 ? (
        <p className="mt-2 text-xs text-zinc-500">No findings.</p>
      ) : (
        <ul className="mt-2 list-disc space-y-1 pl-4 text-sm text-zinc-700 dark:text-zinc-300">
          {items.map((item, i) => (
            <li key={i}>{item}</li>
          ))}
        </ul>
      )}
    </div>
  );
}

function CostRow({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex items-baseline justify-between gap-2">
      <dt className="text-zinc-500">{label}</dt>
      <dd className="font-mono">{value}</dd>
    </div>
  );
}

// ───────────────────────────────────────────────────────────────────────────
// Agent topology — swimlane of per-agent activity + agent-to-agent message log.
// This section is the "show me how the multi-agent system actually works"
// story we tell on every run. It maps 1:1 to the wire shape produced by
// CloudTranslator.Agents.StubRunOrchestrator.BuildAgentTopology.
// ───────────────────────────────────────────────────────────────────────────

function AgentTopologySection({ topology }: { topology: AgentTopology }) {
  // Sort activities by start time so the swimlane reads chronologically.
  const ordered = [...topology.activities].sort((a, b) => {
    const aStart = a.startedAt ? Date.parse(a.startedAt) : 0;
    const bStart = b.startedAt ? Date.parse(b.startedAt) : 0;
    return aStart - bStart;
  });
  const totalCost = topology.activities.reduce(
    (sum, a) => sum + (a.costUsd ?? 0),
    0
  );
  const totalInputTokens = topology.activities.reduce(
    (sum, a) => sum + (a.inputTokens ?? 0),
    0
  );
  const totalOutputTokens = topology.activities.reduce(
    (sum, a) => sum + (a.outputTokens ?? 0),
    0
  );

  return (
    <section>
      <div className="mb-3 flex flex-wrap items-end justify-between gap-3">
        <div>
          <h2 className="text-lg font-semibold tracking-tight">
            Agent activity
          </h2>
          <p className="text-sm text-zinc-500">
            {topology.activities.length} agents collaborated in{" "}
            {formatDurationMs(topology.totalDurationMs)} to produce this run.
            Watch how they hand off work to one another.
          </p>
        </div>
        <div className="flex flex-wrap gap-2 text-xs">
          <span className="rounded-full border border-emerald-200 bg-emerald-50 px-2 py-0.5 font-semibold text-emerald-700 dark:border-emerald-900/40 dark:bg-emerald-950/40 dark:text-emerald-300">
            ~{formatNumber(totalInputTokens + totalOutputTokens)} tokens
          </span>
          <span className="rounded-full border border-amber-200 bg-amber-50 px-2 py-0.5 font-semibold text-amber-700 dark:border-amber-900/40 dark:bg-amber-950/40 dark:text-amber-300">
            ~{formatUsd(totalCost)} agent cost
          </span>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-3 md:grid-cols-2 xl:grid-cols-3">
        {ordered.map((activity) => (
          <AgentSwimlaneCard key={activity.agent} activity={activity} />
        ))}
      </div>

      <div className="mt-6">
        <h3 className="mb-1 text-base font-semibold tracking-tight">
          Agent conversation
        </h3>
        <p className="mb-3 text-sm text-zinc-500">
          {topology.messages.length} messages exchanged between agents during
          this run.
        </p>
        <ol className="space-y-2">
          {topology.messages.map((msg) => (
            <AgentMessageRow key={msg.sequence} message={msg} />
          ))}
        </ol>
      </div>
    </section>
  );
}

function AgentSwimlaneCard({ activity }: { activity: AgentActivity }) {
  const tone = agentStatusTone(activity.status);
  return (
    <article className="flex h-full flex-col gap-2 rounded-xl border border-zinc-200 bg-white p-3 text-sm dark:border-zinc-800 dark:bg-zinc-900/60">
      <header className="flex items-start justify-between gap-2">
        <div>
          <h4 className="font-semibold tracking-tight">{activity.agent}</h4>
          <p className="text-xs text-zinc-500">{activity.role}</p>
        </div>
        <span
          className={`shrink-0 rounded-full px-2 py-0.5 text-[10px] font-semibold uppercase tracking-wide ${tone.pill}`}
        >
          {activity.status}
        </span>
      </header>
      <p className="text-xs text-zinc-600 dark:text-zinc-300">
        <span className="font-medium text-zinc-700 dark:text-zinc-200">
          Step:
        </span>{" "}
        {activity.currentStep}
      </p>
      {activity.output && (
        <p className="rounded-md bg-zinc-50 px-2 py-1.5 text-xs text-zinc-600 dark:bg-zinc-950/40 dark:text-zinc-300">
          {activity.output}
        </p>
      )}
      <dl className="mt-auto grid grid-cols-3 gap-x-2 gap-y-1 pt-1 text-[11px]">
        <div>
          <dt className="text-zinc-500">Duration</dt>
          <dd className="font-mono text-zinc-700 dark:text-zinc-200">
            {activity.durationMs ? formatDurationMs(activity.durationMs) : "—"}
          </dd>
        </div>
        <div>
          <dt className="text-zinc-500">Tokens</dt>
          <dd className="font-mono text-zinc-700 dark:text-zinc-200">
            {formatNumber(
              (activity.inputTokens ?? 0) + (activity.outputTokens ?? 0)
            )}
          </dd>
        </div>
        <div>
          <dt className="text-zinc-500">Cost</dt>
          <dd className="font-mono text-zinc-700 dark:text-zinc-200">
            {activity.costUsd !== undefined ? formatUsd(activity.costUsd) : "—"}
          </dd>
        </div>
      </dl>
    </article>
  );
}

function AgentMessageRow({ message }: { message: AgentMessage }) {
  const tone = messageKindTone(message.kind);
  const toLabel = message.to === "*" ? "all agents" : message.to;
  return (
    <li className="flex flex-col gap-1 rounded-lg border border-zinc-200 bg-white px-3 py-2 text-sm dark:border-zinc-800 dark:bg-zinc-900/60">
      <div className="flex flex-wrap items-center gap-2 text-xs">
        <span className="font-mono text-zinc-400">#{message.sequence}</span>
        <span className="font-semibold text-zinc-700 dark:text-zinc-200">
          {message.from}
        </span>
        <span className="text-zinc-400">→</span>
        <span className="font-semibold text-zinc-700 dark:text-zinc-200">
          {toLabel}
        </span>
        <span
          className={`rounded-full px-2 py-0.5 text-[10px] font-semibold uppercase tracking-wide ${tone.pill}`}
        >
          {message.kind}
        </span>
        {message.refId && (
          <span className="rounded bg-zinc-100 px-1.5 py-0.5 font-mono text-[10px] text-zinc-600 dark:bg-zinc-800 dark:text-zinc-300">
            {message.refId}
          </span>
        )}
      </div>
      <p className="font-medium text-zinc-800 dark:text-zinc-100">
        {message.topic}
      </p>
      <p className="text-xs text-zinc-600 dark:text-zinc-300">
        {message.summary}
      </p>
    </li>
  );
}

function agentStatusTone(status: AgentActivity["status"]) {
  switch (status) {
    case "completed":
      return {
        pill: "bg-emerald-100 text-emerald-700 dark:bg-emerald-950/40 dark:text-emerald-300",
      };
    case "running":
      return {
        pill: "bg-amber-100 text-amber-700 dark:bg-amber-950/40 dark:text-amber-300 animate-pulse",
      };
    case "failed":
      return {
        pill: "bg-rose-100 text-rose-700 dark:bg-rose-950/40 dark:text-rose-300",
      };
    case "skipped":
      return {
        pill: "bg-zinc-100 text-zinc-600 dark:bg-zinc-800 dark:text-zinc-300",
      };
    default:
      return {
        pill: "bg-sky-100 text-sky-700 dark:bg-sky-950/40 dark:text-sky-300",
      };
  }
}

function messageKindTone(kind: AgentMessageKind) {
  switch (kind) {
    case "request":
      return {
        pill: "bg-sky-100 text-sky-700 dark:bg-sky-950/40 dark:text-sky-300",
      };
    case "response":
      return {
        pill: "bg-emerald-100 text-emerald-700 dark:bg-emerald-950/40 dark:text-emerald-300",
      };
    case "handoff":
      return {
        pill: "bg-violet-100 text-violet-700 dark:bg-violet-950/40 dark:text-violet-300",
      };
    case "broadcast":
      return {
        pill: "bg-amber-100 text-amber-700 dark:bg-amber-950/40 dark:text-amber-300",
      };
    case "question":
      return {
        pill: "bg-indigo-100 text-indigo-700 dark:bg-indigo-950/40 dark:text-indigo-300",
      };
    case "answer":
      return {
        pill: "bg-teal-100 text-teal-700 dark:bg-teal-950/40 dark:text-teal-300",
      };
    case "critique":
      return {
        pill: "bg-rose-100 text-rose-700 dark:bg-rose-950/40 dark:text-rose-300",
      };
    default:
      return {
        pill: "bg-zinc-100 text-zinc-600 dark:bg-zinc-800 dark:text-zinc-300",
      };
  }
}

function formatDurationMs(ms: number): string {
  if (ms < 1000) return `${ms} ms`;
  const seconds = ms / 1000;
  if (seconds < 60) return `${seconds.toFixed(1)} s`;
  const minutes = Math.floor(seconds / 60);
  const rem = Math.round(seconds % 60);
  return `${minutes}m ${rem}s`;
}

// ───────────────────────────────────────────────────────────────────────────
// Proposed agents — roadmap of focused specialists we could add next.
// ───────────────────────────────────────────────────────────────────────────

function ProposedAgentsSection({ agents }: { agents: ProposedAgent[] }) {
  // Sort by priority (5 highest) so most-valuable additions surface first.
  const ordered = [...agents].sort((a, b) => b.priority - a.priority);

  return (
    <section>
      <div className="mb-3">
        <h2 className="text-lg font-semibold tracking-tight">
          Roadmap: focused agents to add next
        </h2>
        <p className="text-sm text-zinc-500">
          The orchestrator suggests specialist agents that would harden the
          migration story for this exact workload. Higher priority = bigger
          near-term win.
        </p>
      </div>
      <div className="grid grid-cols-1 gap-3 md:grid-cols-2 xl:grid-cols-3">
        {ordered.map((agent) => (
          <ProposedAgentCard key={agent.name} agent={agent} />
        ))}
      </div>
    </section>
  );
}

function ProposedAgentCard({ agent }: { agent: ProposedAgent }) {
  return (
    <article className="flex h-full flex-col gap-2 rounded-xl border border-zinc-200 bg-white p-3 text-sm dark:border-zinc-800 dark:bg-zinc-900/60">
      <header className="flex items-start justify-between gap-2">
        <div>
          <h4 className="font-semibold tracking-tight">{agent.name}</h4>
          <p className="text-xs text-zinc-500">{agent.role}</p>
        </div>
        <span
          className="shrink-0 font-mono text-xs text-amber-500"
          aria-label={`Priority ${agent.priority} of 5`}
          title={`Priority ${agent.priority} of 5`}
        >
          {priorityStars(agent.priority)}
        </span>
      </header>
      <p className="text-xs text-zinc-600 dark:text-zinc-300">{agent.why}</p>
      {agent.inputs.length > 0 && (
        <div className="flex flex-wrap items-center gap-1 text-[10px]">
          <span className="text-zinc-500">in:</span>
          {agent.inputs.map((i) => (
            <span
              key={i}
              className="rounded bg-zinc-100 px-1.5 py-0.5 font-mono text-zinc-700 dark:bg-zinc-800 dark:text-zinc-200"
            >
              {i}
            </span>
          ))}
        </div>
      )}
      {agent.outputs.length > 0 && (
        <div className="flex flex-wrap items-center gap-1 text-[10px]">
          <span className="text-zinc-500">out:</span>
          {agent.outputs.map((o) => (
            <span
              key={o}
              className="rounded bg-emerald-50 px-1.5 py-0.5 font-mono text-emerald-700 dark:bg-emerald-950/40 dark:text-emerald-300"
            >
              {o}
            </span>
          ))}
        </div>
      )}
      {agent.dependsOn.length > 0 && (
        <div className="flex flex-wrap items-center gap-1 text-[10px]">
          <span className="text-zinc-500">depends on:</span>
          {agent.dependsOn.map((d) => (
            <span
              key={d}
              className="rounded border border-zinc-200 px-1.5 py-0.5 font-mono text-zinc-600 dark:border-zinc-700 dark:text-zinc-300"
            >
              {d}
            </span>
          ))}
        </div>
      )}
      <div className="mt-auto flex items-center justify-between pt-1">
        <span className="rounded-full border border-zinc-200 bg-zinc-50 px-2 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-zinc-600 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-300">
          {agent.status}
        </span>
        <button
          type="button"
          className="cursor-not-allowed rounded-md border border-zinc-200 bg-white px-2 py-1 text-[11px] font-medium text-zinc-500 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-400"
          disabled
          title="Roadmap item — not yet wired into the live pipeline"
        >
          Add to pipeline
        </button>
      </div>
    </article>
  );
}

function priorityStars(n: number): string {
  const clamped = Math.max(0, Math.min(5, n));
  return "★".repeat(clamped) + "☆".repeat(5 - clamped);
}
