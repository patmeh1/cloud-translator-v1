import { getRun, listRuns } from "../../_data/runs";
import { RunDetailClient } from "./RunDetailClient";

interface PageProps {
  params: Promise<{ id: string }>;
}

export function generateStaticParams() {
  return listRuns().map((r) => ({ id: r.id }));
}

export async function generateMetadata({ params }: PageProps) {
  const { id } = await params;
  const run = getRun(id);
  return {
    title: run ? `${run.title} · Cloud Translator` : "Run · Cloud Translator",
  };
}

/**
 * Server shell for /runs/[id]. Looks up a mock seed for SSR (so dashboard
 * links keep working with no API), then hands off to a client component that
 * (a) hydrates from `/api/runs/{id}` when the API is configured,
 * (b) auto-refreshes while the run is still pending/running, and
 * (c) exposes download buttons for the generated Bicep, Terraform, and
 *     Mermaid artifacts.
 */
export default async function RunDetailPage({ params }: PageProps) {
  const { id } = await params;
  const initialRun = getRun(id) ?? null;
  return <RunDetailClient runId={id} initialRun={initialRun} />;
}
