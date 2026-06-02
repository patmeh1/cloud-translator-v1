"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { SAMPLES, getSample } from "../_data/samples";
import { createRun, DuplicateRunError, isApiConfigured } from "../_lib/api";
import type { SourceArtifact, SourceCloud } from "../_data/runs";

type Cloud = "aws" | "gcp" | "unknown";
type Region = "swedencentral" | "westeurope" | "canadacentral" | "centralus";

const REGIONS: { value: Region; label: string }[] = [
  { value: "swedencentral", label: "Sweden Central (primary)" },
  { value: "westeurope", label: "West Europe" },
  { value: "canadacentral", label: "Canada Central (alt primary)" },
  { value: "centralus", label: "Central US" },
];

/** Best-effort mapping from file extension → SourceArtifact.kind. */
function artifactKindFor(name: string): SourceArtifact["kind"] {
  const lower = name.toLowerCase();
  if (
    lower.endsWith(".png") ||
    lower.endsWith(".jpg") ||
    lower.endsWith(".jpeg") ||
    lower.endsWith(".pdf") ||
    lower.endsWith(".xml")
  ) {
    return "diagram";
  }
  if (lower.endsWith(".tf")) return "terraform";
  if (lower.endsWith(".yaml") || lower.endsWith(".yml") || lower.endsWith(".json")) {
    return "kubernetes";
  }
  return "prose";
}

export default function TranslatePage() {
  const router = useRouter();
  const [cloud, setCloud] = useState<Cloud>("aws");
  const [region, setRegion] = useState<Region>("swedencentral");
  const [prose, setProse] = useState("");
  const [fileName, setFileName] = useState<string | null>(null);
  const [businessUseCase, setBusinessUseCase] = useState("");
  const [businessGoal, setBusinessGoal] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [activeSampleId, setActiveSampleId] = useState<string | null>(null);
  const [targetRunId, setTargetRunId] = useState<string>(
    "run_01HXX8N4Q9L7DM",
  );
  // Set when the API returns 409 — gives the user a choice to open the
  // existing run or POST again with ?force=true.
  const [duplicate, setDuplicate] = useState<{
    id: string;
    title: string;
    createdAt: string;
  } | null>(null);
  const apiOn = isApiConfigured();

  function loadSample(id: string) {
    const sample = getSample(id);
    if (!sample) return;
    setActiveSampleId(sample.id);
    setCloud(sample.cloud);
    setRegion(sample.defaultRegion);
    setProse(sample.prose);
    setFileName(null);
    setTargetRunId(sample.exampleRunId);
    setDuplicate(null);
  }

  function clearSample() {
    setActiveSampleId(null);
    setProse("");
    setFileName(null);
    setTargetRunId("run_01HXX8N4Q9L7DM");
    setDuplicate(null);
  }

  function onFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const f = e.target.files?.[0];
    setFileName(f?.name ?? null);
    if (f) {
      setActiveSampleId(null);
    }
    setDuplicate(null);
  }

  function onProseChange(e: React.ChangeEvent<HTMLTextAreaElement>) {
    setProse(e.target.value);
    if (activeSampleId) setActiveSampleId(null);
    if (duplicate) setDuplicate(null);
  }

  async function submitRun(force: boolean) {
    setSubmitting(true);
    setSubmitError(null);

    if (!apiOn) {
      // Mock path: same Phase 0.5 behaviour — navigate to the matching sample.
      setTimeout(() => router.push(`/runs/${targetRunId}`), 600);
      return;
    }

    try {
      // "unknown" → default to AWS for now (the Intake agent will infer
      // properly in 1.1). The form requires a value to keep API schema sane.
      const sourceCloud: SourceCloud = cloud === "gcp" ? "gcp" : "aws";
      const artifact: SourceArtifact | undefined = fileName
        ? {
            kind: artifactKindFor(fileName),
            name: fileName,
            prose: prose.trim() || undefined,
          }
        : undefined;
      const run = await createRun(
        {
          sourceCloud,
          prose: prose.trim() || undefined,
          sourceArtifact: artifact,
          targetRegion: region,
          businessUseCase: businessUseCase.trim() || undefined,
          businessGoal: businessGoal.trim() || undefined,
        },
        { force },
      );
      // Live-API runs have IDs that aren't in the static export's
      // generateStaticParams list, so navigating to /runs/<new-id>/ would
      // 404 against Azure Static Web App and fall back to the home page.
      // Route through /runs/live/?id=... — a non-dynamic page that's always
      // pre-rendered and reads the id at runtime. See app/runs/live/page.tsx.
      router.push(`/runs/live/?id=${encodeURIComponent(run.id)}`);
    } catch (err) {
      if (err instanceof DuplicateRunError) {
        setDuplicate({
          id: err.info.duplicateOfRunId,
          title: err.info.duplicateOfTitle,
          createdAt: err.info.duplicateCreatedAt,
        });
        setSubmitting(false);
        return;
      }
      setSubmitError(err instanceof Error ? err.message : String(err));
      setSubmitting(false);
    }
  }

  function onSubmit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    void submitRun(false);
  }

  const activeSample = activeSampleId ? getSample(activeSampleId) : null;

  return (
    <div className="mx-auto w-full max-w-4xl px-6 py-12">
      <header className="mb-8">
        <h1 className="text-3xl font-semibold tracking-tight">
          Start a translation
        </h1>
        <p className="mt-2 text-zinc-600 dark:text-zinc-400">
          Upload a diagram, paste IaC, or describe your architecture — or load
          one of the prepared samples below to see what good input looks like.
        </p>
      </header>

      {/* Sample picker */}
      <section className="mb-6 rounded-2xl border border-zinc-200 bg-white p-5 dark:border-zinc-800 dark:bg-zinc-950">
        <div className="mb-3 flex flex-wrap items-baseline justify-between gap-2">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-zinc-500">
            Try a sample
          </h2>
          {activeSampleId && (
            <button
              type="button"
              onClick={clearSample}
              className="text-xs text-zinc-500 underline-offset-2 hover:underline"
            >
              Clear sample
            </button>
          )}
        </div>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          {SAMPLES.map((s) => {
            const active = activeSampleId === s.id;
            return (
              <button
                key={s.id}
                type="button"
                onClick={() => loadSample(s.id)}
                className={`flex flex-col items-start gap-1 rounded-xl border p-4 text-left transition-colors ${
                  active
                    ? "border-zinc-900 bg-zinc-50 dark:border-zinc-100 dark:bg-zinc-900"
                    : "border-zinc-200 hover:bg-zinc-50 dark:border-zinc-800 dark:hover:bg-zinc-900"
                }`}
              >
                <span className="text-xs font-semibold uppercase tracking-wide text-zinc-500">
                  {s.cloud} · {s.format}
                </span>
                <span className="text-sm font-medium">{s.title}</span>
                <span className="line-clamp-2 text-xs text-zinc-500">
                  {s.prose}
                </span>
              </button>
            );
          })}
        </div>
        {activeSample && (
          <details className="mt-4 rounded-lg border border-zinc-200 bg-zinc-50 p-3 text-xs dark:border-zinc-800 dark:bg-zinc-900">
            <summary className="cursor-pointer font-medium">
              Show source excerpt ({activeSample.sourcePath})
            </summary>
            <pre className="mt-2 overflow-x-auto whitespace-pre-wrap font-mono leading-5 text-zinc-700 dark:text-zinc-300">
              {activeSample.excerpt}
            </pre>
          </details>
        )}
      </section>

      <form
        onSubmit={onSubmit}
        className="grid grid-cols-1 gap-8 rounded-2xl border border-zinc-200 bg-white p-6 dark:border-zinc-800 dark:bg-zinc-950"
      >
        {/* Source cloud */}
        <fieldset>
          <legend className="mb-3 text-sm font-semibold">Source cloud</legend>
          <div className="flex flex-wrap gap-2">
            {(
              [
                { v: "aws", l: "AWS" },
                { v: "gcp", l: "GCP" },
                { v: "unknown", l: "Let the Intake agent decide" },
              ] as const
            ).map((opt) => (
              <label
                key={opt.v}
                className={`cursor-pointer rounded-full border px-4 py-1.5 text-sm transition-colors ${
                  cloud === opt.v
                    ? "border-zinc-900 bg-zinc-900 text-white dark:border-zinc-100 dark:bg-zinc-100 dark:text-zinc-900"
                    : "border-zinc-300 hover:bg-zinc-100 dark:border-zinc-700 dark:hover:bg-zinc-900"
                }`}
              >
                <input
                  type="radio"
                  name="cloud"
                  value={opt.v}
                  checked={cloud === opt.v}
                  onChange={() => setCloud(opt.v)}
                  className="sr-only"
                />
                {opt.l}
              </label>
            ))}
          </div>
        </fieldset>

        {/* File upload */}
        <fieldset>
          <legend className="mb-3 text-sm font-semibold">
            Diagram or IaC file{" "}
            <span className="font-normal text-zinc-500">(optional)</span>
          </legend>
          <label
            htmlFor="upload"
            className="flex cursor-pointer flex-col items-center justify-center gap-2 rounded-xl border-2 border-dashed border-zinc-300 bg-zinc-50 px-6 py-10 text-center text-sm transition-colors hover:bg-zinc-100 dark:border-zinc-700 dark:bg-zinc-900 dark:hover:bg-zinc-800"
          >
            <svg
              className="h-6 w-6 text-zinc-500"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.5"
            >
              <path
                d="M12 16V4m0 0L8 8m4-4l4 4M4 20h16"
                strokeLinecap="round"
                strokeLinejoin="round"
              />
            </svg>
            <span className="font-medium">
              {fileName ?? "Drop a PNG, JPG, PDF, draw.io XML, .tf, or .yaml"}
            </span>
            <span className="text-xs text-zinc-500">Up to 10 MB</span>
            <input
              id="upload"
              type="file"
              className="sr-only"
              accept=".png,.jpg,.jpeg,.pdf,.xml,.tf,.yaml,.yml,.json"
              onChange={onFileChange}
            />
          </label>
        </fieldset>

        {/* Prose description */}
        <fieldset>
          <legend className="mb-3 text-sm font-semibold">
            Or describe the architecture
          </legend>
          <textarea
            value={prose}
            onChange={onProseChange}
            rows={8}
            placeholder="Example: A Node.js API on EC2 behind an ALB, talking to RDS Postgres and S3 for image uploads. Auth via Cognito."
            className="block w-full rounded-lg border border-zinc-300 bg-white p-3 text-sm shadow-sm focus:border-zinc-900 focus:outline-none focus:ring-1 focus:ring-zinc-900 dark:border-zinc-700 dark:bg-zinc-900 dark:focus:border-zinc-300 dark:focus:ring-zinc-300"
          />
        </fieldset>

        {/* Target region */}
        <fieldset>
          <legend className="mb-3 text-sm font-semibold">
            Target Azure region
          </legend>
          <select
            value={region}
            onChange={(e) => setRegion(e.target.value as Region)}
            className="block w-full max-w-sm rounded-lg border border-zinc-300 bg-white p-2.5 text-sm shadow-sm focus:border-zinc-900 focus:outline-none focus:ring-1 focus:ring-zinc-900 dark:border-zinc-700 dark:bg-zinc-900 dark:focus:border-zinc-300 dark:focus:ring-zinc-300"
          >
            {REGIONS.map((r) => (
              <option key={r.value} value={r.value}>
                {r.label}
              </option>
            ))}
          </select>
        </fieldset>

        {/* Business context (optional) */}
        <fieldset className="rounded-xl border border-dashed border-zinc-300 p-4 dark:border-zinc-700">
          <legend className="px-2 text-sm font-semibold">
            Business context{" "}
            <span className="font-normal text-zinc-500">(optional)</span>
          </legend>
          <p className="mb-4 text-xs text-zinc-500">
            Sharing the &ldquo;why&rdquo; lets the Sales and Architecture agents
            tailor the executive summary, prioritise the right WAF pillars, and
            propose Azure services that line up with the outcome you actually
            care about.
          </p>
          <div className="grid grid-cols-1 gap-4">
            <label className="block">
              <span className="mb-1 block text-xs font-medium text-zinc-600 dark:text-zinc-400">
                Business use case
              </span>
              <input
                type="text"
                value={businessUseCase}
                onChange={(e) => {
                  setBusinessUseCase(e.target.value);
                  if (duplicate) setDuplicate(null);
                }}
                placeholder="e.g. Customer-facing e-commerce checkout"
                className="block w-full rounded-lg border border-zinc-300 bg-white p-2.5 text-sm shadow-sm focus:border-zinc-900 focus:outline-none focus:ring-1 focus:ring-zinc-900 dark:border-zinc-700 dark:bg-zinc-900 dark:focus:border-zinc-300 dark:focus:ring-zinc-300"
              />
            </label>
            <label className="block">
              <span className="mb-1 block text-xs font-medium text-zinc-600 dark:text-zinc-400">
                Business goal
              </span>
              <textarea
                value={businessGoal}
                onChange={(e) => {
                  setBusinessGoal(e.target.value);
                  if (duplicate) setDuplicate(null);
                }}
                rows={3}
                placeholder="e.g. Reduce hosting cost by 20% within 6 months while improving DR posture."
                className="block w-full rounded-lg border border-zinc-300 bg-white p-2.5 text-sm shadow-sm focus:border-zinc-900 focus:outline-none focus:ring-1 focus:ring-zinc-900 dark:border-zinc-700 dark:bg-zinc-900 dark:focus:border-zinc-300 dark:focus:ring-zinc-300"
              />
            </label>
          </div>
        </fieldset>

        <div className="flex flex-col gap-3 border-t border-zinc-200 pt-6 dark:border-zinc-800">
          {submitError && (
            <p className="rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-xs text-rose-700 dark:border-rose-900/50 dark:bg-rose-950/40 dark:text-rose-300">
              {submitError}
            </p>
          )}
          {duplicate && (
            <div className="rounded-lg border border-amber-300 bg-amber-50 px-4 py-3 text-sm text-amber-900 dark:border-amber-900/50 dark:bg-amber-950/40 dark:text-amber-200">
              <p className="font-semibold">
                Looks like you already ran this exact translation.
              </p>
              <p className="mt-1 text-xs text-amber-800/90 dark:text-amber-200/90">
                Matched <span className="font-mono">{duplicate.id}</span> &mdash;{" "}
                <em>{duplicate.title}</em>, created{" "}
                {new Date(duplicate.createdAt).toLocaleString()}. We blocked the
                duplicate to keep your run list clean. Open the existing run, or
                run it again anyway if you really want a fresh copy.
              </p>
              <div className="mt-3 flex flex-wrap gap-2">
                <button
                  type="button"
                  onClick={() =>
                    router.push(
                      `/runs/live/?id=${encodeURIComponent(duplicate.id)}`,
                    )
                  }
                  className="rounded-full bg-amber-900 px-4 py-1.5 text-xs font-medium text-amber-50 hover:bg-amber-800 dark:bg-amber-200 dark:text-amber-950 dark:hover:bg-amber-100"
                >
                  Open existing run
                </button>
                <button
                  type="button"
                  onClick={() => void submitRun(true)}
                  disabled={submitting}
                  className="rounded-full border border-amber-900/40 px-4 py-1.5 text-xs font-medium text-amber-900 hover:bg-amber-100 disabled:opacity-50 dark:border-amber-200/40 dark:text-amber-100 dark:hover:bg-amber-900/40"
                >
                  {submitting ? "Starting…" : "Run again anyway"}
                </button>
              </div>
            </div>
          )}
          <div className="flex items-center justify-between">
            <p className="text-xs text-zinc-500">
              {apiOn
                ? "Live API · clicking Start posts to /api/runs and opens the new run."
                : "Phase 0.5 demo · clicking Start opens the matching sample run."}
            </p>
            <button
              type="submit"
              disabled={submitting || (!fileName && prose.trim().length === 0)}
              className="rounded-full bg-zinc-900 px-5 py-2.5 text-sm font-medium text-white transition-colors hover:bg-zinc-700 disabled:cursor-not-allowed disabled:opacity-50 dark:bg-zinc-100 dark:text-zinc-900 dark:hover:bg-zinc-300"
            >
              {submitting ? "Starting…" : "Start translation"}
            </button>
          </div>
        </div>
      </form>
    </div>
  );
}
