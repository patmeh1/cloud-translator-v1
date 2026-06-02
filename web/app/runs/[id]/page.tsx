import Link from "next/link";
import { notFound } from "next/navigation";
import {
  getRun,
  listRuns,
  formatUsd,
  formatNumber,
  statusBadgeClasses,
} from "../../_data/runs";
import { CodeTabs } from "./CodeTabs";

interface PageProps {
  params: Promise<{ id: string }>;
}

export function generateStaticParams() {
  return listRuns().map((r) => ({ id: r.id }));
}

export async function generateMetadata({ params }: PageProps) {
  const { id } = await params;
  const run = getRun(id);
  return {
    title: run ? `${run.title} · Cloud Translator` : "Run not found",
  };
}

export default async function RunDetailPage({ params }: PageProps) {
  const { id } = await params;
  const run = getRun(id);
  if (!run) {
    notFound();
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
      <header className="mb-8 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-3xl font-semibold tracking-tight">
            {run.title}
          </h1>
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

      {/* Path */}
      <div className="mb-8 flex items-center gap-3 rounded-xl border border-zinc-200 bg-white px-4 py-3 text-sm dark:border-zinc-800 dark:bg-zinc-950">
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
              <div className="mb-4 flex h-48 items-center justify-center rounded-lg bg-gradient-to-br from-blue-50 via-indigo-50 to-purple-50 text-sm text-zinc-500 dark:from-blue-950/50 dark:via-indigo-950/50 dark:to-purple-950/50">
                Diagram preview · Excalidraw embed in Phase 1
              </div>
              <p className="text-sm leading-6 text-zinc-700 dark:text-zinc-300">
                {run.diagramSummary || "Diagram will appear here once the run completes."}
              </p>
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
              <WafCard title="Operational excellence" items={run.waf.operations} />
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
              <CostRow
                label="Model"
                value={formatUsd(run.cost.modelCostUsd)}
              />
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
