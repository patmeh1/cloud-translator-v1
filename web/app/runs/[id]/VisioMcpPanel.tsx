"use client";

/**
 * VisioMcpPanel — surfaces the VisioMcpAgent's output to the user as both a
 * download button and a quick "what is this?" explainer pointing at the
 * Visio MCP server VS Code extension by DeveshPrasad.
 *
 * The spec itself is built server-side (StubRunOrchestrator.BuildVisioSpec).
 * We just need to expose the JSON for download + give the user a one-liner
 * about how to consume it.
 */

import { useState } from "react";

import type { VisioSpec } from "@/app/_data/runs";

const MARKETPLACE_URL =
  "https://marketplace.visualstudio.com/items?itemName=DeveshPrasad.visio-mcp-server";

interface Props {
  runId: string;
  spec: VisioSpec;
  /** Pre-computed download URL (null when the API base isn't configured). */
  downloadUrl: string | null;
}

export function VisioMcpPanel({ runId, spec, downloadUrl }: Props) {
  const [copied, setCopied] = useState(false);

  const totalNodes = spec.nodes.length;
  const iconified = spec.nodes.filter((n) => n.iconResolved).length;
  const unresolved = totalNodes - iconified;

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(JSON.stringify(spec, null, 2));
      setCopied(true);
      window.setTimeout(() => setCopied(false), 1800);
    } catch {
      // ignore; older browsers without clipboard permission
    }
  };

  // Fallback: when the API isn't configured we can still hand the user the
  // spec by generating a data URL on the fly.
  const fallbackHref = downloadUrl
    ? null
    : `data:application/json;charset=utf-8,${encodeURIComponent(
        JSON.stringify(spec, null, 2),
      )}`;
  const href = downloadUrl ?? fallbackHref ?? "#";
  const downloadName = `${runId}.visio.json`;

  return (
    <section
      aria-labelledby="visio-mcp-heading"
      className="rounded-xl border border-sky-200 bg-sky-50/60 p-5 dark:border-sky-900/60 dark:bg-sky-950/30"
    >
      <div className="flex items-start justify-between gap-4">
        <div className="min-w-0 flex-1">
          <h3
            id="visio-mcp-heading"
            className="text-base font-semibold tracking-tight text-sky-900 dark:text-sky-100"
          >
            Export to Visio MCP
          </h3>
          <p className="mt-1 text-sm text-sky-900/80 dark:text-sky-100/80">
            The <code className="rounded bg-sky-200/60 px-1 py-0.5 text-xs dark:bg-sky-900/60">VisioMcpAgent</code>{" "}
            rebound the Mermaid graph to the official{" "}
            <a
              href="https://learn.microsoft.com/en-us/azure/architecture/icons/"
              target="_blank"
              rel="noreferrer"
              className="underline underline-offset-2"
            >
              Azure architecture icon pack
            </a>{" "}
            ({spec.iconPack.version}). Hand the JSON spec below to the{" "}
            <a
              href={MARKETPLACE_URL}
              target="_blank"
              rel="noreferrer"
              className="underline underline-offset-2"
            >
              Visio MCP server VS Code extension
            </a>{" "}
            to render a styled <code className="rounded bg-sky-200/60 px-1 py-0.5 text-xs dark:bg-sky-900/60">.vsdx</code>.
          </p>
        </div>
      </div>

      <dl className="mt-4 grid grid-cols-2 gap-3 text-sm sm:grid-cols-4">
        <Stat label="Nodes" value={totalNodes} />
        <Stat
          label="Icons resolved"
          value={`${iconified} / ${totalNodes}`}
          tone={unresolved === 0 ? "good" : "warn"}
        />
        <Stat label="Edges" value={spec.edges.length} />
        <Stat label="Icon pack" value={spec.iconPack.version} />
      </dl>

      <div className="mt-4 flex flex-wrap items-center gap-2">
        <a
          href={href}
          download={downloadName}
          className="inline-flex items-center gap-2 rounded-md bg-sky-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-sky-700 focus:outline-none focus:ring-2 focus:ring-sky-500 focus:ring-offset-2 dark:focus:ring-offset-zinc-900"
        >
          <DownloadIcon />
          Download Visio spec
        </a>
        <button
          type="button"
          onClick={handleCopy}
          className="inline-flex items-center gap-2 rounded-md border border-sky-300 bg-white px-3 py-1.5 text-sm font-medium text-sky-800 hover:bg-sky-100 focus:outline-none focus:ring-2 focus:ring-sky-500 focus:ring-offset-2 dark:border-sky-700 dark:bg-zinc-900 dark:text-sky-100 dark:hover:bg-zinc-800 dark:focus:ring-offset-zinc-900"
          aria-live="polite"
        >
          {copied ? "Copied!" : "Copy JSON"}
        </button>
        <a
          href={MARKETPLACE_URL}
          target="_blank"
          rel="noreferrer"
          className="inline-flex items-center gap-2 rounded-md border border-sky-300 bg-white px-3 py-1.5 text-sm font-medium text-sky-800 hover:bg-sky-100 dark:border-sky-700 dark:bg-zinc-900 dark:text-sky-100 dark:hover:bg-zinc-800"
        >
          Get the extension
        </a>
      </div>

      <details className="mt-4 text-sm text-sky-900/90 dark:text-sky-100/90">
        <summary className="cursor-pointer select-none font-medium">
          Setup instructions
        </summary>
        <ol className="mt-2 list-decimal space-y-1 pl-5">
          <li>
            Install the{" "}
            <a
              href={MARKETPLACE_URL}
              target="_blank"
              rel="noreferrer"
              className="underline underline-offset-2"
            >
              Visio MCP server VS Code extension
            </a>
            .
          </li>
          <li>
            Run{" "}
            <code className="rounded bg-sky-200/60 px-1 py-0.5 text-xs dark:bg-sky-900/60">
              ./assets/azure-icons/refresh.sh
            </code>{" "}
            once to materialize the official icon SVGs locally (they live under{" "}
            <code className="rounded bg-sky-200/60 px-1 py-0.5 text-xs dark:bg-sky-900/60">
              {spec.iconPack.localRoot}
            </code>
            ).
          </li>
          <li>
            Download the spec above and feed it to the extension; every node's{" "}
            <code className="rounded bg-sky-200/60 px-1 py-0.5 text-xs dark:bg-sky-900/60">
              iconRelativePath
            </code>{" "}
            resolves under that local root.
          </li>
        </ol>
        <p className="mt-2 text-xs text-sky-900/70 dark:text-sky-100/70">
          {spec.instructions}
        </p>
      </details>

      <details className="mt-3 text-sm text-sky-900/90 dark:text-sky-100/90">
        <summary className="cursor-pointer select-none font-medium">
          Iconified nodes ({totalNodes})
        </summary>
        <div className="mt-2 overflow-hidden rounded-md border border-sky-200 bg-white dark:border-sky-900 dark:bg-zinc-950">
          <table className="w-full text-left text-xs">
            <thead className="bg-sky-100/60 text-[10px] uppercase tracking-wide text-sky-900 dark:bg-sky-900/30 dark:text-sky-200">
              <tr>
                <th className="px-3 py-2 font-medium">Node</th>
                <th className="px-3 py-2 font-medium">Layer</th>
                <th className="px-3 py-2 font-medium">Azure service</th>
                <th className="px-3 py-2 font-medium">Icon</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-sky-100 dark:divide-sky-900/50">
              {spec.nodes.map((n) => (
                <tr key={n.id} className="align-top">
                  <td className="px-3 py-2 font-mono text-[11px] text-sky-700 dark:text-sky-300">
                    {n.id}
                  </td>
                  <td className="px-3 py-2 text-zinc-600 dark:text-zinc-400">
                    {n.layer}
                  </td>
                  <td className="px-3 py-2 font-medium">
                    {n.displayName ?? n.azureService ?? n.label}
                  </td>
                  <td className="px-3 py-2 text-zinc-500 dark:text-zinc-500">
                    {n.iconResolved ? (
                      <code className="text-[11px]">
                        {n.iconRelativePath}
                      </code>
                    ) : (
                      <span className="text-amber-700 dark:text-amber-300">
                        fallback tile
                      </span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </details>
    </section>
  );
}

function Stat({
  label,
  value,
  tone = "neutral",
}: {
  label: string;
  value: string | number;
  tone?: "neutral" | "good" | "warn";
}) {
  const toneClass =
    tone === "good"
      ? "text-emerald-700 dark:text-emerald-300"
      : tone === "warn"
        ? "text-amber-700 dark:text-amber-300"
        : "text-sky-900 dark:text-sky-100";
  return (
    <div className="rounded-md border border-sky-200/60 bg-white/60 px-3 py-2 dark:border-sky-900/60 dark:bg-zinc-950/40">
      <dt className="text-[10px] uppercase tracking-wide text-sky-700/80 dark:text-sky-300/80">
        {label}
      </dt>
      <dd className={`mt-0.5 text-sm font-semibold ${toneClass}`}>{value}</dd>
    </div>
  );
}

function DownloadIcon() {
  return (
    <svg
      xmlns="http://www.w3.org/2000/svg"
      width="14"
      height="14"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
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
