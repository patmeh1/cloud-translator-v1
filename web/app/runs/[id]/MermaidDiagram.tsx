"use client";

import { useEffect, useId, useRef, useState } from "react";

interface Props {
  /** Mermaid graph source (e.g. `flowchart LR ...`). */
  source: string;
  /** Optional short prose description rendered above the SVG. */
  summary?: string;
}

/**
 * Renders a Mermaid diagram client-side. The mermaid package is dynamically
 * imported so it stays out of the static export of every server bundle, and
 * the rendered SVG is injected into a div by id — Mermaid v11's render() API.
 *
 * The renderer auto-detects light vs dark mode via prefers-color-scheme and
 * re-renders on theme changes.
 */
export function MermaidDiagram({ source, summary }: Props) {
  const containerRef = useRef<HTMLDivElement | null>(null);
  const reactId = useId();
  const renderId = `mmd-${reactId.replace(/[:]/g, "")}`;
  const [error, setError] = useState<string | null>(null);
  const [zoom, setZoom] = useState(1);

  useEffect(() => {
    let cancelled = false;

    async function render() {
      if (!source) return;
      try {
        const mermaid = (await import("mermaid")).default;
        const dark =
          typeof window !== "undefined" &&
          window.matchMedia?.("(prefers-color-scheme: dark)").matches;
        mermaid.initialize({
          startOnLoad: false,
          theme: dark ? "dark" : "default",
          securityLevel: "strict",
          fontFamily: "ui-sans-serif, system-ui, sans-serif",
        });
        const { svg } = await mermaid.render(renderId, source);
        if (cancelled) return;
        if (containerRef.current) {
          containerRef.current.innerHTML = svg;
        }
        setError(null);
      } catch (err) {
        if (cancelled) return;
        setError(err instanceof Error ? err.message : String(err));
      }
    }

    render();
    return () => {
      cancelled = true;
    };
  }, [source, renderId]);

  if (!source) {
    return null;
  }

  return (
    <div className="rounded-xl border border-zinc-200 bg-white p-4 dark:border-zinc-800 dark:bg-zinc-950">
      {summary && (
        <p className="mb-3 text-sm text-zinc-600 dark:text-zinc-300">
          {summary}
        </p>
      )}
      <div className="flex items-center justify-end gap-2 pb-2">
        <button
          type="button"
          onClick={() => setZoom((z) => Math.max(0.5, z - 0.1))}
          className="rounded border border-zinc-200 px-2 py-0.5 text-xs text-zinc-600 hover:bg-zinc-50 dark:border-zinc-700 dark:text-zinc-300 dark:hover:bg-zinc-900"
          aria-label="Zoom out"
        >
          −
        </button>
        <span className="font-mono text-xs text-zinc-500">
          {(zoom * 100).toFixed(0)}%
        </span>
        <button
          type="button"
          onClick={() => setZoom((z) => Math.min(2, z + 0.1))}
          className="rounded border border-zinc-200 px-2 py-0.5 text-xs text-zinc-600 hover:bg-zinc-50 dark:border-zinc-700 dark:text-zinc-300 dark:hover:bg-zinc-900"
          aria-label="Zoom in"
        >
          +
        </button>
        <button
          type="button"
          onClick={() => setZoom(1)}
          className="rounded border border-zinc-200 px-2 py-0.5 text-xs text-zinc-600 hover:bg-zinc-50 dark:border-zinc-700 dark:text-zinc-300 dark:hover:bg-zinc-900"
        >
          Reset
        </button>
      </div>
      {error ? (
        <div className="rounded-md border border-rose-200 bg-rose-50 px-3 py-2 text-xs text-rose-700 dark:border-rose-900/50 dark:bg-rose-950/40 dark:text-rose-300">
          Could not render diagram: {error}
        </div>
      ) : (
        <div className="overflow-auto">
          <div
            ref={containerRef}
            className="origin-top-left transition-transform [&_svg]:max-w-none"
            style={{ transform: `scale(${zoom})` }}
            aria-label="Translated Azure architecture diagram"
          />
        </div>
      )}
      <details className="mt-3 text-xs text-zinc-500">
        <summary className="cursor-pointer">Show Mermaid source</summary>
        <pre className="mt-2 overflow-x-auto rounded bg-zinc-50 p-2 font-mono text-[11px] leading-5 text-zinc-700 dark:bg-zinc-900 dark:text-zinc-300">
          {source}
        </pre>
      </details>
    </div>
  );
}
