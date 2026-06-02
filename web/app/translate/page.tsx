"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { SAMPLES, getSample } from "../_data/samples";

type Cloud = "aws" | "gcp" | "unknown";
type Region = "swedencentral" | "westeurope" | "canadacentral" | "centralus";

const REGIONS: { value: Region; label: string }[] = [
  { value: "swedencentral", label: "Sweden Central (primary)" },
  { value: "westeurope", label: "West Europe" },
  { value: "canadacentral", label: "Canada Central (alt primary)" },
  { value: "centralus", label: "Central US" },
];

export default function TranslatePage() {
  const router = useRouter();
  const [cloud, setCloud] = useState<Cloud>("aws");
  const [region, setRegion] = useState<Region>("swedencentral");
  const [prose, setProse] = useState("");
  const [fileName, setFileName] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [activeSampleId, setActiveSampleId] = useState<string | null>(null);
  const [targetRunId, setTargetRunId] = useState<string>(
    "run_01HXX8N4Q9L7DM",
  );

  function loadSample(id: string) {
    const sample = getSample(id);
    if (!sample) return;
    setActiveSampleId(sample.id);
    setCloud(sample.cloud);
    setRegion(sample.defaultRegion);
    setProse(sample.prose);
    setFileName(null);
    setTargetRunId(sample.exampleRunId);
  }

  function clearSample() {
    setActiveSampleId(null);
    setProse("");
    setFileName(null);
    setTargetRunId("run_01HXX8N4Q9L7DM");
  }

  function onFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const f = e.target.files?.[0];
    setFileName(f?.name ?? null);
    if (f) {
      setActiveSampleId(null);
    }
  }

  function onProseChange(e: React.ChangeEvent<HTMLTextAreaElement>) {
    setProse(e.target.value);
    if (activeSampleId) setActiveSampleId(null);
  }

  function onSubmit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setSubmitting(true);
    // Phase 0.5: simulate a run start by navigating to the matching mock run.
    // Phase 1: POST /api/runs with the multipart form, then navigate to the
    // returned run id.
    setTimeout(() => router.push(`/runs/${targetRunId}`), 600);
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

        <div className="flex items-center justify-between border-t border-zinc-200 pt-6 dark:border-zinc-800">
          <p className="text-xs text-zinc-500">
            Phase 0.5 demo — clicking <em>Start</em> opens the matching sample
            run. Live agents land in Phase 1.
          </p>
          <button
            type="submit"
            disabled={submitting || (!fileName && prose.trim().length === 0)}
            className="rounded-full bg-zinc-900 px-5 py-2.5 text-sm font-medium text-white transition-colors hover:bg-zinc-700 disabled:cursor-not-allowed disabled:opacity-50 dark:bg-zinc-100 dark:text-zinc-900 dark:hover:bg-zinc-300"
          >
            {submitting ? "Starting…" : "Start translation"}
          </button>
        </div>
      </form>
    </div>
  );
}
