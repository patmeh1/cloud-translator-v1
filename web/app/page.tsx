export const metadata = {
  title: "Cloud Translator",
  description:
    "Translate AWS and GCP architectures into Azure — routed through the other hyperscaler so you can see the full picture.",
};

export default function Home() {
  return (
    <main className="flex min-h-screen flex-col bg-zinc-50 font-sans text-zinc-900 dark:bg-black dark:text-zinc-100">
      <header className="border-b border-zinc-200 dark:border-zinc-800">
        <div className="mx-auto flex max-w-5xl items-center justify-between px-6 py-4">
          <div className="flex items-center gap-3">
            <div className="h-8 w-8 rounded-lg bg-gradient-to-br from-blue-500 to-purple-600" />
            <span className="text-lg font-semibold tracking-tight">
              Cloud Translator
            </span>
          </div>
          <nav className="hidden gap-6 text-sm text-zinc-600 dark:text-zinc-400 sm:flex">
            <a href="#how" className="hover:text-zinc-900 dark:hover:text-zinc-100">
              How it works
            </a>
            <a href="#agents" className="hover:text-zinc-900 dark:hover:text-zinc-100">
              Agents
            </a>
            <a href="#status" className="hover:text-zinc-900 dark:hover:text-zinc-100">
              Status
            </a>
          </nav>
        </div>
      </header>

      <section className="mx-auto flex max-w-5xl flex-1 flex-col items-start gap-8 px-6 py-20">
        <span className="rounded-full bg-blue-100 px-3 py-1 text-xs font-medium text-blue-700 dark:bg-blue-950 dark:text-blue-300">
          Phase 0 · skeleton up, agents wiring next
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
          <a
            href="#how"
            className="rounded-full bg-zinc-900 px-5 py-2.5 text-sm font-medium text-white transition-colors hover:bg-zinc-700 dark:bg-zinc-100 dark:text-zinc-900 dark:hover:bg-zinc-300"
          >
            See how it works
          </a>
          <a
            href="https://github.com"
            className="rounded-full border border-zinc-300 px-5 py-2.5 text-sm font-medium transition-colors hover:bg-zinc-100 dark:border-zinc-700 dark:hover:bg-zinc-900"
          >
            View source
          </a>
        </div>
      </section>

      <section
        id="agents"
        className="mx-auto w-full max-w-5xl border-t border-zinc-200 px-6 py-16 dark:border-zinc-800"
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

      <footer className="border-t border-zinc-200 px-6 py-6 text-center text-xs text-zinc-500 dark:border-zinc-800 dark:text-zinc-500">
        Cloud Translator · skeleton build · MIT licensed
      </footer>
    </main>
  );
}
