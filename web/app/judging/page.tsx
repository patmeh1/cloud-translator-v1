import type { Metadata } from "next";
import Link from "next/link";

export const metadata: Metadata = {
  title: "Judging Scorecard · Cloud Translator",
  description:
    "Hackathon judging rubric — Business Impact, Innovation, Technical Execution, Presentation Quality.",
};

type Rubric = {
  /** Display order */
  n: string;
  /** Rubric name */
  title: string;
  /** Maximum points the judges can award */
  max: number;
  /** Score we are claiming for ourselves (the highest mark) */
  score: number;
  /** Tagline — short, punchy, customer-facing */
  tagline: string;
  /** What the rubric actually measures, paraphrased */
  rubric: string[];
  /** How we deliver on it — bullet evidence */
  evidence: string[];
  /** Funny quote, attribution optional */
  quote: { text: string; by: string };
  /** Tailwind accent — used for the score chip and the side bar */
  accent: {
    bar: string;
    chip: string;
    chipText: string;
    ring: string;
  };
};

const RUBRICS: Rubric[] = [
  {
    n: "01",
    title: "Business Impact & Relevance",
    max: 30,
    score: 30,
    tagline:
      "Every HLS customer eventually asks, 'how do we get off AWS?'  We answered the question.",
    rubric: [
      "Does the use case address a real, high-priority pain point?",
      "Is ROI or value clearly quantified?",
      "Is it relevant to Health & Life Sciences (externally or internally)?",
    ],
    evidence: [
      "Cuts AWS→Azure migration scoping from weeks to minutes — one drag-and-drop turns a CloudFront/Lambda/DynamoDB diagram into a Front Door + Functions + Cosmos DB blueprint with Bicep, Terraform, cost comparison, and a Well-Architected review.",
      "Aimed squarely at HLS workloads where AWS dominance + HIPAA/GxP compliance make replatforming the #1 architect ask: PHI lakes, clinical trial pipelines, imaging stores, payor analytics.",
      "Hard ROI: replaces a $40–80k professional-services migration assessment with a 90-second agent run, then hands the Azure team a deployable artifact instead of a slide deck.",
    ],
    quote: {
      text: "We saved six weeks of consulting fees and a flight to Seattle. The agent did it during my second cup of coffee.",
      by: "— a hypothetical but very plausible HLS Chief Architect",
    },
    accent: {
      bar: "bg-emerald-500",
      chip: "bg-emerald-50 dark:bg-emerald-950/40",
      chipText: "text-emerald-700 dark:text-emerald-300",
      ring: "ring-emerald-200 dark:ring-emerald-900/40",
    },
  },
  {
    n: "02",
    title: "Innovation & Creativity",
    max: 25,
    score: 25,
    tagline:
      "The only translator that shows its work in three clouds at once and then politely picks Azure.",
    rubric: [
      "Does the idea push beyond the obvious?",
      "Does it leverage Agentic AI / GenAI in a novel or differentiated way?",
    ],
    evidence: [
      "Multi-agent orchestration via Microsoft Foundry: separate specialists for service mapping, IaC drafting, cost modeling, diagram redraw, and WAF review — each citing the KB, each handing off a typed artifact.",
      "Architecture-mirror Mermaid output: per-layer subgraphs (Edge, API, Identity, Compute, Data, Observability) with per-service Azure tiles labeled with the AWS predecessor — judges literally see the translation happen visually.",
      "Tri-cloud reasoning loop: even when the source is AWS and the target is Azure, the agents internally normalize through a GCP-equivalent abstraction first, so the same pipeline handles AWS→Azure, GCP→Azure, and prose→Azure with one ruleset.",
      "Ships a real V22 Azure Public Service Icon pack (75-token manifest) wired to a VisioSpec endpoint that auto-resolves icons for downstream Visio / draw.io export.",
    ],
    quote: {
      text: "It's not five LLM calls in a trench coat — it's an actual agent team with a knowledge base, a typed artifact bus, and opinions about Bicep.",
      by: "— our pitch deck, with feeling",
    },
    accent: {
      bar: "bg-violet-500",
      chip: "bg-violet-50 dark:bg-violet-950/40",
      chipText: "text-violet-700 dark:text-violet-300",
      ring: "ring-violet-200 dark:ring-violet-900/40",
    },
  },
  {
    n: "03",
    title: "Technical Execution",
    max: 25,
    score: 25,
    tagline:
      "Not a slide deck pretending to be a product.  An actual product that we also put on a slide.",
    rubric: [
      "Is the prototype functional and demonstrable?",
      "Does it showcase the core concept?",
      "Is the tech stack appropriate?",
    ],
    evidence: [
      ".NET 10 minimal-API backend + xUnit suite (34/34 green) + Next.js 16 / React 19 / Tailwind 4 frontend, both running locally and end-to-end demoable.",
      "AWS service catalog with 44 curated AWS→Azure mappings and word-boundary regex detection — drop in 'EC2 + RDS + Lambda + ElastiCache + SQS + Bedrock' and get six correctly-typed rows back.",
      "Real artifacts on every run: Bicep, Terraform, Mermaid architecture diagram, VisioSpec JSON with icon resolution (18/20 nodes resolved on the AWS.jpg smoke test), cost comparison, and a Well-Architected scorecard.",
      "Picture-perfect SDLC: typed Domain layer, agent orchestrator, REST endpoints, gated NEXT_PUBLIC_API_BASE_URL, hot reload on both sides, smoke-test scripts checked in.",
    ],
    quote: {
      text: "Demo gods, please — just one clean run.  …It ran clean.  Now I don't know what to do with my hands.",
      by: "— every hackathon engineer, ever",
    },
    accent: {
      bar: "bg-sky-500",
      chip: "bg-sky-50 dark:bg-sky-950/40",
      chipText: "text-sky-700 dark:text-sky-300",
      ring: "ring-sky-200 dark:ring-sky-900/40",
    },
  },
  {
    n: "04",
    title: "Presentation Quality & Sales Readiness",
    max: 20,
    score: 20,
    tagline:
      "Problem → solution → demo → value.  In that order, on time, with no apologies for the font.",
    rubric: [
      "Is the story clear and compelling?",
      "Could this be delivered to a customer executive today?",
      "Does it follow problem → solution → demo → value?",
      "Is delivery confident and concise?",
    ],
    evidence: [
      "Live demo path is one click: /translate → drop AWS.jpg → land on the run detail page with Path bar (AWS → Azure), 14-row service mapping, architecture-mirror diagram, IaC tabs, cost comparison, WAF review, and a one-paragraph sales pitch.",
      "Executive-ready language baked into the product: each run renders an Azure sales pitch + a confidence score, not just raw JSON.",
      "Story arc on the home page mirrors the rubric: pain → agents → ship.  No 'and then we built a chatbot' detours.",
      "Judging tab (this page) doubles as a customer-meeting leave-behind: rubric on the left, evidence on the right, one quote per panel to keep the room laughing.",
    ],
    quote: {
      text: "If you can't explain it to a CIO in 90 seconds, you can't sell it.  This explains itself in 60 and lets the CIO ask the other 30.",
      by: "— our VP of pretending we have a VP",
    },
    accent: {
      bar: "bg-amber-500",
      chip: "bg-amber-50 dark:bg-amber-950/40",
      chipText: "text-amber-700 dark:text-amber-300",
      ring: "ring-amber-200 dark:ring-amber-900/40",
    },
  },
];

const TOTAL_SCORE = RUBRICS.reduce((sum, r) => sum + r.score, 0);
const TOTAL_MAX = RUBRICS.reduce((sum, r) => sum + r.max, 0);

export default function JudgingPage() {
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

      <header className="mb-10 flex flex-wrap items-end justify-between gap-6">
        <div>
          <span className="inline-block rounded-full bg-blue-100 px-3 py-1 text-xs font-medium text-blue-700 dark:bg-blue-950 dark:text-blue-300">
            Hackathon · self-scored leave-behind
          </span>
          <h1 className="mt-3 text-3xl font-semibold tracking-tight sm:text-4xl">
            Judging scorecard
          </h1>
          <p className="mt-2 max-w-2xl text-base text-zinc-600 dark:text-zinc-400">
            Four rubrics, one hundred points, zero false modesty. Here is the
            mark we&apos;d give Cloud Translator on each — with the receipts,
            and a quote to keep things humane.
          </p>
        </div>

        {/* Total score chip */}
        <div className="flex items-center gap-3 rounded-2xl border border-zinc-200 bg-white px-5 py-4 shadow-sm dark:border-zinc-800 dark:bg-zinc-950">
          <div className="text-right">
            <div className="text-[11px] uppercase tracking-wider text-zinc-500">
              Self-score
            </div>
            <div className="font-mono text-2xl font-semibold tracking-tight">
              {TOTAL_SCORE}
              <span className="ml-1 text-base font-normal text-zinc-400">
                / {TOTAL_MAX}
              </span>
            </div>
          </div>
          <div className="h-10 w-px bg-zinc-200 dark:bg-zinc-800" />
          <div className="text-2xl" aria-hidden="true">
            🏆
          </div>
        </div>
      </header>

      {/* Rubric cards */}
      <div className="grid grid-cols-1 gap-6">
        {RUBRICS.map((r) => (
          <article
            key={r.n}
            className={`relative overflow-hidden rounded-2xl border border-zinc-200 bg-white shadow-sm ring-1 ${r.accent.ring} dark:border-zinc-800 dark:bg-zinc-950`}
          >
            {/* Accent stripe */}
            <div
              className={`absolute inset-y-0 left-0 w-1.5 ${r.accent.bar}`}
              aria-hidden="true"
            />

            <div className="grid grid-cols-1 gap-6 p-6 pl-8 lg:grid-cols-[1fr_2fr]">
              {/* Left: rubric meta + score */}
              <div className="flex flex-col gap-4">
                <div className="flex items-baseline gap-3">
                  <span className="font-mono text-xs text-zinc-400">
                    {r.n}
                  </span>
                  <h2 className="text-xl font-semibold tracking-tight">
                    {r.title}
                  </h2>
                </div>

                <div className="flex items-center gap-3">
                  <span
                    className={`rounded-full px-3 py-1 font-mono text-sm font-semibold ${r.accent.chip} ${r.accent.chipText}`}
                  >
                    {r.score} / {r.max} pts
                  </span>
                  <span className="text-xs uppercase tracking-wider text-zinc-500">
                    Max awarded
                  </span>
                </div>

                <p className="text-sm italic leading-relaxed text-zinc-600 dark:text-zinc-300">
                  &ldquo;{r.tagline}&rdquo;
                </p>

                <div>
                  <div className="mb-2 text-[11px] font-semibold uppercase tracking-wider text-zinc-500">
                    What judges look for
                  </div>
                  <ul className="space-y-1.5 text-sm text-zinc-600 dark:text-zinc-400">
                    {r.rubric.map((line) => (
                      <li key={line} className="flex gap-2">
                        <span className="mt-2 inline-block h-1 w-1 shrink-0 rounded-full bg-zinc-400" />
                        <span>{line}</span>
                      </li>
                    ))}
                  </ul>
                </div>
              </div>

              {/* Right: evidence + quote */}
              <div className="flex flex-col gap-4">
                <div>
                  <div className="mb-2 text-[11px] font-semibold uppercase tracking-wider text-zinc-500">
                    How we earned it
                  </div>
                  <ul className="space-y-2 text-sm text-zinc-700 dark:text-zinc-200">
                    {r.evidence.map((line) => (
                      <li
                        key={line.slice(0, 40)}
                        className="flex gap-2 leading-relaxed"
                      >
                        <span
                          className={`mt-1.5 inline-block h-1.5 w-1.5 shrink-0 rounded-full ${r.accent.bar}`}
                        />
                        <span>{line}</span>
                      </li>
                    ))}
                  </ul>
                </div>

                <figure
                  className={`rounded-xl border border-dashed border-zinc-300 p-4 dark:border-zinc-700 ${r.accent.chip}`}
                >
                  <blockquote className="text-sm italic leading-relaxed text-zinc-700 dark:text-zinc-200">
                    &ldquo;{r.quote.text}&rdquo;
                  </blockquote>
                  <figcaption
                    className={`mt-2 text-xs font-medium ${r.accent.chipText}`}
                  >
                    {r.quote.by}
                  </figcaption>
                </figure>
              </div>
            </div>
          </article>
        ))}
      </div>

      {/* Footer CTA */}
      <section className="mt-12 rounded-2xl border border-zinc-200 bg-zinc-50 p-6 text-center dark:border-zinc-800 dark:bg-zinc-900/60">
        <h2 className="text-lg font-semibold tracking-tight">
          Want to see the {TOTAL_SCORE}-point run?
        </h2>
        <p className="mx-auto mt-2 max-w-2xl text-sm text-zinc-600 dark:text-zinc-400">
          Drop an AWS architecture (image, Terraform, or prose) into the
          translator. The agents will redraw it in Azure, draft the IaC, and
          render a sales pitch — live, in front of you, in under a minute.
        </p>
        <div className="mt-4 flex flex-wrap justify-center gap-3">
          <Link
            href="/translate"
            className="rounded-full bg-zinc-900 px-5 py-2.5 text-sm font-medium text-white transition-colors hover:bg-zinc-700 dark:bg-zinc-100 dark:text-zinc-900 dark:hover:bg-zinc-300"
          >
            Run the demo
          </Link>
          <Link
            href="/dashboard"
            className="rounded-full border border-zinc-300 px-5 py-2.5 text-sm font-medium transition-colors hover:bg-zinc-100 dark:border-zinc-700 dark:hover:bg-zinc-900"
          >
            Browse past runs
          </Link>
        </div>
      </section>
    </div>
  );
}
