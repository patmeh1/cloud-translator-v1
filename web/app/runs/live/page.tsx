"use client";

/**
 * Phase E fix — fully client-rendered run shell that takes its run id from
 * the `?id=` query string instead of the URL path.
 *
 * Why this route exists at all
 * ----------------------------
 * The dashboard's run detail page (`/runs/[id]/`) is a Next.js dynamic
 * route under `output: "export"`. `generateStaticParams()` only emits HTML
 * for the four seeded run ids; any newly-created run id has no
 * pre-rendered page and Azure Static Web App's `navigationFallback` will
 * serve `/index.html` (the home page) on hard refresh AND on
 * `router.push("/runs/<new-id>/")` soft nav (which falls back to a hard
 * nav because the route isn't in the static manifest).
 *
 * `/runs/live/` is a **static**, non-dynamic page that is always emitted
 * to `out/runs/live/index.html`. The Static Web App serves it for both
 * hard and soft navigation. The page reads `?id=<run-id>` from the URL
 * at runtime and mounts the same `RunDetailClient` the dashboard uses,
 * so a fresh run from `/translate` lands here and renders its diagram +
 * mapping just like a pre-seeded run.
 *
 * Existing share links to `/runs/<seeded-id>/` keep working — those four
 * IDs are still pre-rendered.
 */

import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { Suspense } from "react";
import { RunDetailClient } from "../[id]/RunDetailClient";

function LiveRunShell() {
  const params = useSearchParams();
  const id = params.get("id")?.trim();

  if (!id) {
    return (
      <div className="mx-auto w-full max-w-2xl px-6 py-16 text-center">
        <h1 className="text-2xl font-semibold tracking-tight">
          No run selected
        </h1>
        <p className="mt-3 text-zinc-600 dark:text-zinc-400">
          This page renders a translation run by id. Pass{" "}
          <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-sm dark:bg-zinc-800">
            ?id=&lt;run-id&gt;
          </code>{" "}
          in the URL, or start a new translation.
        </p>
        <div className="mt-6 flex justify-center gap-3">
          <Link
            href="/translate"
            className="rounded-md bg-zinc-900 px-4 py-2 text-sm font-medium text-white hover:bg-zinc-700 dark:bg-zinc-100 dark:text-zinc-900 dark:hover:bg-zinc-300"
          >
            Start a translation
          </Link>
          <Link
            href="/"
            className="rounded-md border border-zinc-300 px-4 py-2 text-sm font-medium hover:bg-zinc-50 dark:border-zinc-700 dark:hover:bg-zinc-900"
          >
            Back to dashboard
          </Link>
        </div>
      </div>
    );
  }

  // `initialRun={null}` forces the client to fetch from the API. That's the
  // whole point of this route: the id only exists in the running browser.
  return <RunDetailClient runId={id} initialRun={null} />;
}

export default function LiveRunPage() {
  return (
    <Suspense
      fallback={
        <div className="mx-auto w-full max-w-2xl px-6 py-16 text-center text-sm text-zinc-500">
          Loading run…
        </div>
      }
    >
      <LiveRunShell />
    </Suspense>
  );
}
