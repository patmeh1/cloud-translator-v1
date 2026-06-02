import Link from "next/link";
import {
  listRuns,
  formatUsd,
  formatNumber,
  statusBadgeClasses,
} from "../_data/runs";

export const metadata = {
  title: "Dashboard · Cloud Translator",
};

export default function DashboardPage() {
  const runs = listRuns();
  const totalRuns = runs.length;
  const completedRuns = runs.filter((r) => r.status === "completed").length;
  const totalSpend = runs.reduce((s, r) => s + r.cost.totalUsd, 0);
  const avgSpend = totalRuns === 0 ? 0 : totalSpend / totalRuns;
  const totalInputTokens = runs.reduce((s, r) => s + r.cost.inputTokens, 0);
  const totalOutputTokens = runs.reduce((s, r) => s + r.cost.outputTokens, 0);

  return (
    <div className="mx-auto w-full max-w-6xl px-6 py-12">
      <header className="mb-8 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-3xl font-semibold tracking-tight">Dashboard</h1>
          <p className="mt-2 text-zinc-600 dark:text-zinc-400">
            Your translation runs with per-run cost. Phase 0.5 uses seeded
            sample data — Phase 1 reads from the API.
          </p>
        </div>
        <Link
          href="/translate"
          className="rounded-full bg-zinc-900 px-4 py-2 text-sm font-medium text-white transition-colors hover:bg-zinc-700 dark:bg-zinc-100 dark:text-zinc-900 dark:hover:bg-zinc-300"
        >
          + New translation
        </Link>
      </header>

      {/* Summary cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <SummaryCard label="Total runs" value={formatNumber(totalRuns)} />
        <SummaryCard
          label="Completed"
          value={`${completedRuns} / ${totalRuns}`}
        />
        <SummaryCard
          label="Spend (sample)"
          value={formatUsd(totalSpend)}
          hint={`avg ${formatUsd(avgSpend)} / run`}
        />
        <SummaryCard
          label="Tokens"
          value={formatNumber(totalInputTokens + totalOutputTokens)}
          hint={`${formatNumber(totalInputTokens)} in · ${formatNumber(totalOutputTokens)} out`}
        />
      </div>

      {/* Runs table */}
      <section className="mt-10">
        <h2 className="mb-4 text-lg font-semibold tracking-tight">
          Recent runs
        </h2>
        <div className="overflow-hidden rounded-2xl border border-zinc-200 bg-white dark:border-zinc-800 dark:bg-zinc-950">
          <table className="w-full text-left text-sm">
            <thead className="border-b border-zinc-200 bg-zinc-50 text-xs uppercase tracking-wide text-zinc-500 dark:border-zinc-800 dark:bg-zinc-900">
              <tr>
                <th className="px-4 py-3 font-medium">Run</th>
                <th className="px-4 py-3 font-medium">Path</th>
                <th className="px-4 py-3 font-medium">Status</th>
                <th className="px-4 py-3 text-right font-medium">Cost</th>
                <th className="px-4 py-3 text-right font-medium">Tokens</th>
                <th className="px-4 py-3 text-right font-medium">Duration</th>
                <th className="px-4 py-3 font-medium">Created</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-zinc-200 dark:divide-zinc-800">
              {runs.map((run) => {
                const tokens = run.cost.inputTokens + run.cost.outputTokens;
                return (
                  <tr
                    key={run.id}
                    className="transition-colors hover:bg-zinc-50 dark:hover:bg-zinc-900"
                  >
                    <td className="px-4 py-3">
                      <Link
                        href={`/runs/${run.id}`}
                        className="font-medium hover:underline"
                      >
                        {run.title}
                      </Link>
                      <div className="font-mono text-xs text-zinc-500">
                        {run.id}
                      </div>
                    </td>
                    <td className="px-4 py-3">
                      <span className="uppercase">{run.sourceCloud}</span>
                      <span className="text-zinc-400"> → </span>
                      <span className="uppercase">
                        {run.intermediateCloud}
                      </span>
                      <span className="text-zinc-400"> → </span>
                      <span>Azure</span>
                    </td>
                    <td className="px-4 py-3">
                      <span
                        className={`inline-block rounded-full px-2.5 py-0.5 text-xs font-medium ${statusBadgeClasses(run.status)}`}
                      >
                        {run.status}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-right font-mono">
                      {formatUsd(run.cost.totalUsd)}
                    </td>
                    <td className="px-4 py-3 text-right font-mono text-zinc-500">
                      {formatNumber(tokens)}
                    </td>
                    <td className="px-4 py-3 text-right font-mono text-zinc-500">
                      {run.durationSeconds
                        ? `${run.durationSeconds}s`
                        : "—"}
                    </td>
                    <td className="px-4 py-3 text-zinc-500">
                      {new Date(run.createdAt).toLocaleString()}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>

      <p className="mt-6 text-xs text-zinc-500">
        Costs computed from token usage × Foundry model unit prices (sample
        values). Real numbers will be sourced from the Foundry usage callbacks
        in Phase 1.
      </p>
    </div>
  );
}

function SummaryCard({
  label,
  value,
  hint,
}: {
  label: string;
  value: string;
  hint?: string;
}) {
  return (
    <div className="rounded-xl border border-zinc-200 bg-white p-5 dark:border-zinc-800 dark:bg-zinc-950">
      <div className="text-xs uppercase tracking-wide text-zinc-500">
        {label}
      </div>
      <div className="mt-2 text-2xl font-semibold">{value}</div>
      {hint && (
        <div className="mt-1 text-xs text-zinc-500">{hint}</div>
      )}
    </div>
  );
}
