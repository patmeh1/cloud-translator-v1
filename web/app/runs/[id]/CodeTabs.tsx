"use client";

import { useState } from "react";

export function CodeTabs({
  bicep,
  terraform,
}: {
  bicep: string;
  terraform: string;
}) {
  const [active, setActive] = useState<"bicep" | "terraform">("bicep");
  const code = active === "bicep" ? bicep : terraform;
  return (
    <div className="overflow-hidden rounded-xl border border-zinc-200 bg-white dark:border-zinc-800 dark:bg-zinc-950">
      <div className="flex border-b border-zinc-200 dark:border-zinc-800">
        {(
          [
            { v: "bicep", l: "Bicep" },
            { v: "terraform", l: "Terraform" },
          ] as const
        ).map((tab) => (
          <button
            key={tab.v}
            onClick={() => setActive(tab.v)}
            className={`px-4 py-2 text-sm font-medium transition-colors ${
              active === tab.v
                ? "border-b-2 border-zinc-900 text-zinc-900 dark:border-zinc-100 dark:text-zinc-100"
                : "text-zinc-500 hover:text-zinc-900 dark:hover:text-zinc-200"
            }`}
          >
            {tab.l}
          </button>
        ))}
      </div>
      <pre className="overflow-x-auto p-4 text-xs leading-6">
        <code className="font-mono">{code || "// Not yet generated."}</code>
      </pre>
    </div>
  );
}
