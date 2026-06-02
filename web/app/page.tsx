import Link from "next/link";

export default function Home() {
  return (
    <div className="flex flex-col">
      {/* Hero */}
      <section className="mx-auto flex w-full max-w-6xl flex-1 flex-col items-start gap-8 px-6 py-20">
        <span className="rounded-full bg-blue-100 px-3 py-1 text-xs font-medium text-blue-700 dark:bg-blue-950 dark:text-blue-300">
          Phase 0.5 · UI shell up, agents wiring next
        </span>
        <h1 className="max-w-3xl text-4xl font-semibold leading-tight tracking-tight sm:text-5xl">
          Translate AWS or GCP architectures into Azure — with the full picture
          of how they&apos;d look in the other hyperscaler first.
        </h1>
        <p className="max-w-2xl text-lg leading-8 text-zinc-600 dark:text-zinc-400">
          Drop in a diagram, a chunk of Terraform, or a prose description. A
          team of Microsoft Foundry agents will map every service through the
          other major cloud and into Azure, redraw the diagram, draft Bicep and
          Terraform, compare costs, and review against the Well-Architected
          Framework.
        </p>
        <div className="flex flex-wrap gap-3">
          <Link
            href="/translate"
            className="rounded-full bg-zinc-900 px-5 py-2.5 text-sm font-medium text-white transition-colors hover:bg-zinc-700 dark:bg-zinc-100 dark:text-zinc-900 dark:hover:bg-zinc-300"
          >
            Start a translation
          </Link>
          <Link
            href="/dashboard"
            className="rounded-full border border-zinc-300 px-5 py-2.5 text-sm font-medium transition-colors hover:bg-zinc-100 dark:border-zinc-700 dark:hover:bg-zinc-900"
          >
            View dashboard
          </Link>
        </div>
      </section>

      {/* How it works */}
      <section
        id="how"
        className="mx-auto w-full max-w-6xl border-t border-zinc-200 px-6 py-16 dark:border-zinc-800"
      >
        <h2 className="text-2xl font-semibold tracking-tight">How it works</h2>
        <ol className="mt-8 grid grid-cols-1 gap-4 sm:grid-cols-3">
          {[
            {
              n: "1",
              title: "Drop your source",
              body: "Upload a diagram, paste Terraform / CloudFormation, or describe the architecture in plain English.",
            },
            {
              n: "2",
              title: "Watch the agents",
              body: "Specialists map every service through the other major cloud and into Azure, citing the KB as they go.",
            },
            {
              n: "3",
              title: "Ship the result",
              body: "Get a redrawn Azure diagram, Bicep + Terraform, a cost comparison, and a Well-Architected review.",
            },
          ].map((s) => (
            <li
              key={s.n}
              className="rounded-xl border border-zinc-200 bg-white p-5 dark:border-zinc-800 dark:bg-zinc-950"
            >
              <div className="mb-3 inline-flex h-7 w-7 items-center justify-center rounded-full bg-zinc-900 text-xs font-semibold text-white dark:bg-zinc-100 dark:text-zinc-900">
                {s.n}
              </div>
              <h3 className="text-base font-semibold">{s.title}</h3>
              <p className="mt-1 text-sm text-zinc-600 dark:text-zinc-400">
                {s.body}
              </p>
            </li>
          ))}
        </ol>
      </section>

      {/* Agent topology */}
      <section
        id="agents"
        className="mx-auto w-full max-w-6xl border-t border-zinc-200 px-6 py-16 dark:border-zinc-800"
      >
        <h2 className="text-2xl font-semibold tracking-tight">Agent topology</h2>
        <p className="mt-2 max-w-2xl text-zinc-600 dark:text-zinc-400">
          Ten specialist agents are coordinated by an Orchestrator and gated by
          a final Validation pass.
        </p>
        <ul className="mt-8 grid grid-cols-1 gap-3 text-sm sm:grid-cols-2 lg:grid-cols-5">
          {[
            "Orchestrator",
            "Intake",
            "Source Cloud Specialist",
            "Azure Specialist",
            "Mapping",
            "Architecture",
            "IaC",
            "Security",
            "Cost",
            "Validation",
          ].map((name) => (
            <li
              key={name}
              className="rounded-lg border border-zinc-200 bg-white px-4 py-3 font-medium dark:border-zinc-800 dark:bg-zinc-950"
            >
              {name}
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
}
