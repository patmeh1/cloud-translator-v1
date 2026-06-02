import Link from "next/link";

export const metadata = {
  title: "Help & troubleshooting · Cloud Translator",
};

interface TroubleshootingItem {
  symptom: string;
  cause: string;
  fix: React.ReactNode;
}

const TROUBLESHOOTING: { section: string; items: TroubleshootingItem[] }[] = [
  {
    section: "Sign-in & permissions",
    items: [
      {
        symptom: "Sign-in loops on the Translate page",
        cause:
          "MSAL redirect URI mismatch — the App Registration does not list the SWA hostname.",
        fix: (
          <>
            In Entra ID → App registrations → your client app → Authentication, add
            the SWA hostname (
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              https://&lt;swa&gt;.azurestaticapps.net
            </code>
            ) under <em>Single-page application</em> redirect URIs. Wait ~1
            minute and retry.
          </>
        ),
      },
      {
        symptom: "API returns 403 when starting a translation",
        cause:
          "App Service managed identity is missing one of the data-plane roles.",
        fix: (
          <>
            Confirm the App Service system MI has{" "}
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              Azure AI User
            </code>{" "}
            on the Foundry resource, <em>Search Index Data Reader</em> /{" "}
            <em>Contributor</em> on AI Search, <em>Cosmos DB Built-in Data
            Contributor</em> on the Cosmos account, and <em>Storage Blob Data
            Contributor</em> on the Storage account. Re-run the deployment if a
            role was added — the API caches token scopes.
          </>
        ),
      },
    ],
  },
  {
    section: "Foundry & models",
    items: [
      {
        symptom: "Quota exceeded creating a Foundry model deployment",
        cause:
          "The subscription is at or near the per-region quota for the selected model SKU.",
        fix: (
          <>
            Check current usage in the Azure portal (Subscriptions → Usage +
            quotas → Cognitive Services), then either request a quota increase
            or temporarily set{" "}
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              FOUNDRY__MODELS__CHAT=gpt-4.1-mini
            </code>{" "}
            so the orchestrator uses the smaller model.
          </>
        ),
      },
      {
        symptom: "Run stays stuck in pending forever",
        cause:
          "Either App Service is asleep on a low SKU or the Foundry endpoint is unreachable from the App Service subnet.",
        fix: (
          <>
            Hit{" "}
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              /health/ready
            </code>{" "}
            on the API — it pings Foundry, Cosmos, and Search. In Application
            Insights, filter traces by{" "}
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              operation_Id == &lt;runId&gt;
            </code>{" "}
            to find the failing dependency.
          </>
        ),
      },
    ],
  },
  {
    section: "Regions & availability",
    items: [
      {
        symptom: "“Model not available in this region” during azd up",
        cause:
          "Foundry model availability varies. gpt-4.1 / gpt-4.1-mini are in Sweden Central, East US 2, and several others — but not everywhere.",
        fix: (
          <>
            Re-run with one of the two supported pairings:{" "}
            <strong>Sweden Central + West Europe</strong> or{" "}
            <strong>Canada Central + Central US</strong>. Set both{" "}
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              AZURE_LOCATION
            </code>{" "}
            and{" "}
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              SWA_LOCATION
            </code>{" "}
            in your azd environment before re-running.
          </>
        ),
      },
    ],
  },
  {
    section: "Cost",
    items: [
      {
        symptom: "Daily Foundry spend higher than expected",
        cause:
          "Either a runaway agent loop, an embedding refresh of the whole KB, or someone left the dashboard auto-refreshing.",
        fix: (
          <>
            Open the run in the dashboard — the per-agent cost panel will show
            whether one agent dominates the bill. If embeddings are the
            culprit, the KB indexer should run weekly, not on every push — check{" "}
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              .github/workflows/kb-index.yml
            </code>{" "}
            schedule. Cap per-run tokens via the{" "}
            <code className="rounded bg-zinc-100 px-1.5 py-0.5 text-xs dark:bg-zinc-800">
              FOUNDRY__LIMITS__MAX_TOKENS_PER_RUN
            </code>{" "}
            setting.
          </>
        ),
      },
      {
        symptom: "I want a hard ceiling, not just an alert",
        cause:
          "Azure budgets fire alerts but do not block spend. The app needs to enforce its own cap.",
        fix: (
          <>
            Set a daily budget in the Azure portal with a 50% / 75% / 90% email
            alert chain, and configure the API limit settings above so each run
            stops cleanly when it hits its token budget. Phase 1 adds an
            in-app monthly cap that disables the “Start translation” button.
          </>
        ),
      },
    ],
  },
  {
    section: "Diagram parsing",
    items: [
      {
        symptom: "“Could not parse uploaded diagram”",
        cause:
          "Document Intelligence returned no shapes (image too low-res) or the file is a non-supported format.",
        fix: (
          <>
            Supported: PNG, JPG, PDF, draw.io XML. Re-export at 2× resolution if
            small, or describe the architecture in the prose box instead — the
            Intake agent works from prose just as well.
          </>
        ),
      },
    ],
  },
];

export default function HelpPage() {
  return (
    <div className="mx-auto w-full max-w-5xl px-6 py-12">
      <header className="mb-10">
        <h1 className="text-3xl font-semibold tracking-tight">
          Help & troubleshooting
        </h1>
        <p className="mt-2 text-zinc-600 dark:text-zinc-400">
          The fast path through the most common Cloud Translator issues. Use
          the sections below to jump straight to a symptom; each entry lists
          the likely cause and the fix.
        </p>
      </header>

      {/* Getting started */}
      <section className="mb-12 rounded-2xl border border-zinc-200 bg-white p-6 dark:border-zinc-800 dark:bg-zinc-950">
        <h2 className="text-lg font-semibold tracking-tight">
          Getting started
        </h2>
        <ol className="mt-4 list-decimal space-y-2 pl-5 text-sm leading-6 text-zinc-700 dark:text-zinc-300">
          <li>
            Sign in with your Entra ID account (single-tenant; no consumer MSA).
          </li>
          <li>
            Open{" "}
            <Link
              href="/translate"
              className="font-medium underline decoration-zinc-400 underline-offset-2 hover:decoration-zinc-700 dark:hover:decoration-zinc-300"
            >
              Translate
            </Link>{" "}
            and upload a diagram or paste IaC / prose.
          </li>
          <li>
            Pick the target Azure region (defaults to <em>Sweden Central</em>).
          </li>
          <li>
            Click <em>Start translation</em>. The Orchestrator delegates to the
            Intake agent → Source Cloud Specialist → Azure Specialist → Mapping
            → Architecture → IaC → Security → Cost → Validation.
          </li>
          <li>
            Watch the run on{" "}
            <Link
              href="/dashboard"
              className="font-medium underline decoration-zinc-400 underline-offset-2 hover:decoration-zinc-700 dark:hover:decoration-zinc-300"
            >
              Dashboard
            </Link>{" "}
            and open it once status is <code>completed</code>. The detail page
            has the mapping table, IaC, cost breakdown, and WAF review.
          </li>
        </ol>
      </section>

      {/* How costs are calculated */}
      <section className="mb-12 rounded-2xl border border-zinc-200 bg-white p-6 dark:border-zinc-800 dark:bg-zinc-950">
        <h2 className="text-lg font-semibold tracking-tight">
          How per-run cost is calculated
        </h2>
        <p className="mt-3 text-sm leading-6 text-zinc-700 dark:text-zinc-300">
          Every agent call records its token usage via the Foundry SDK&apos;s
          usage callback. We multiply by the published per-1k unit prices for
          each deployment (chat, embedding) and add the AI Search query cost.
          Storage and Cosmos reads are sub-cent and rolled into a flat
          infrastructure overhead per run. The dashboard shows the raw model
          spend; the per-run detail page itemizes both <em>by model</em> and{" "}
          <em>by agent</em> so you can spot a misbehaving specialist quickly.
        </p>
      </section>

      {/* Troubleshooting sections */}
      <section className="space-y-10">
        <h2 className="text-2xl font-semibold tracking-tight">
          Troubleshooting
        </h2>
        {TROUBLESHOOTING.map((group) => (
          <div key={group.section}>
            <h3 className="mb-4 text-sm font-semibold uppercase tracking-wide text-zinc-500">
              {group.section}
            </h3>
            <div className="space-y-3">
              {group.items.map((item, i) => (
                <details
                  key={i}
                  className="group rounded-xl border border-zinc-200 bg-white p-4 open:bg-zinc-50 dark:border-zinc-800 dark:bg-zinc-950 dark:open:bg-zinc-900"
                >
                  <summary className="cursor-pointer list-none">
                    <div className="flex items-start justify-between gap-3">
                      <span className="font-medium">{item.symptom}</span>
                      <span className="text-xs text-zinc-400 transition-transform group-open:rotate-180">
                        ▾
                      </span>
                    </div>
                  </summary>
                  <div className="mt-3 space-y-2 text-sm leading-6">
                    <p className="text-zinc-500">
                      <strong className="text-zinc-700 dark:text-zinc-300">
                        Likely cause:{" "}
                      </strong>
                      {item.cause}
                    </p>
                    <p className="text-zinc-700 dark:text-zinc-300">
                      <strong>Fix: </strong>
                      {item.fix}
                    </p>
                  </div>
                </details>
              ))}
            </div>
          </div>
        ))}
      </section>

      {/* Where to look next */}
      <section className="mt-12 rounded-2xl border border-zinc-200 bg-white p-6 dark:border-zinc-800 dark:bg-zinc-950">
        <h2 className="text-lg font-semibold tracking-tight">
          Where to look next
        </h2>
        <ul className="mt-3 space-y-2 text-sm">
          <li>
            <strong>App Service logs:</strong> portal → App Service → Log stream.
          </li>
          <li>
            <strong>Application Insights:</strong> portal → Application Insights
            → Failures (filter on <code>operation_Id</code>).
          </li>
          <li>
            <strong>AI Search index health:</strong> portal → AI Search →
            Indexes → cloud-translator-kb → metrics.
          </li>
          <li>
            <strong>Foundry deployments:</strong>{" "}
            <a
              href="https://ai.azure.com"
              target="_blank"
              rel="noreferrer"
              className="underline decoration-zinc-400 underline-offset-2 hover:decoration-zinc-700 dark:hover:decoration-zinc-300"
            >
              ai.azure.com
            </a>{" "}
            → your project → Deployments.
          </li>
          <li>
            <strong>Run artifacts:</strong> Storage account →{" "}
            <code>runs</code> container → <code>&lt;runId&gt;/</code> (diagram
            PNG, Bicep, Terraform, mapping JSON).
          </li>
        </ul>
      </section>
    </div>
  );
}
