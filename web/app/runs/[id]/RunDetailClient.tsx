"use client";

import Link from "next/link";
import { useCallback, useEffect, useRef, useState } from "react";
import {
  formatNumber,
  formatUsd,
  statusBadgeClasses,
  type Run,
} from "../../_data/runs";
import {
  fetchRun,
  isApiConfigured,
  runDownloadUrl,
  type RunArtifactKind,
} from "../../_lib/api";
import { CodeTabs } from "./CodeTabs";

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

      {/* Path */}
      <div className="mb-8 mt-6 flex items-center gap-3 rounded-xl border border-zinc-200 bg-white px-4 py-3 text-sm dark:border-zinc-800 dark:bg-zinc-950">
        <PathBadge label={run.sourceCloud.toUpperCase()} kind="source" />
        <Arrow />
        <PathBadge
          label={run.intermediateCloud.toUpperCase()}
          kind="intermediate"
        />
        <Arrow />
        <PathBadge label="Azure" kind="target" />
      </div>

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
                      <th className="px-4 py-3 font-medium">Source</th>
                      <th className="px-4 py-3 font-medium">Intermediate</th>
                      <th className="px-4 py-3 font-medium">Azure</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-zinc-200 dark:divide-zinc-800">
                    {run.mapping.map((row, i) => (
                      <tr key={i} className="align-top">
                        <td className="px-4 py-3 text-xs uppercase tracking-wide text-zinc-500">
                          {row.layer}
                        </td>
                        <td className="px-4 py-3">{row.source}</td>
                        <td className="px-4 py-3 text-zinc-600 dark:text-zinc-400">
                          {row.intermediate}
                        </td>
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
