"use client";

import { useEffect, useState } from "react";
import { fetchVersion, isApiConfigured } from "../_lib/api";

type Status = "checking" | "live" | "mock" | "down";

const PILL: Record<Status, { label: string; className: string; dot: string }> = {
  checking: {
    label: "API: checking",
    className:
      "bg-zinc-100 text-zinc-600 dark:bg-zinc-900 dark:text-zinc-300",
    dot: "bg-zinc-400",
  },
  live: {
    label: "API: live",
    className:
      "bg-emerald-50 text-emerald-700 dark:bg-emerald-900/30 dark:text-emerald-300",
    dot: "bg-emerald-500",
  },
  mock: {
    label: "API: mock",
    className:
      "bg-zinc-100 text-zinc-600 dark:bg-zinc-900 dark:text-zinc-300",
    dot: "bg-zinc-400",
  },
  down: {
    label: "API: down",
    className:
      "bg-amber-50 text-amber-700 dark:bg-amber-900/30 dark:text-amber-300",
    dot: "bg-amber-500",
  },
};

export function ApiStatusBadge() {
  const [status, setStatus] = useState<Status>(
    isApiConfigured() ? "checking" : "mock",
  );

  useEffect(() => {
    if (!isApiConfigured()) return;
    let alive = true;
    const probe = () => {
      fetchVersion()
        .then(() => alive && setStatus("live"))
        .catch(() => alive && setStatus("down"));
    };
    probe();
    // Re-probe every 15s so a transient backend hiccup self-heals without a
    // page reload. The request is cheap (cached JSON) and gated by `alive`.
    const handle = window.setInterval(probe, 15_000);
    return () => {
      alive = false;
      window.clearInterval(handle);
    };
  }, []);

  const pill = PILL[status];
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-[11px] font-medium ${pill.className}`}
      title={
        status === "mock"
          ? "Set NEXT_PUBLIC_API_BASE_URL at build time to hit the live backend."
          : status === "down"
            ? "Configured API base URL did not respond to /api/version."
            : undefined
      }
    >
      <span className={`h-1.5 w-1.5 rounded-full ${pill.dot}`} />
      {pill.label}
    </span>
  );
}
