// Phase 1.0 API client. Designed to coexist with the mock data layer in
// app/_data/runs.ts: pages still render statically from mocks, and the client
// is opt-in via the NEXT_PUBLIC_API_BASE_URL env var. When set, callers can
// hydrate live data on the client side without breaking the static export.
//
// Wire shape mirrors the C# Run record in api/CloudTranslator.Domain/Run.cs
// (camelCase JSON + enums-as-lowercase-strings). The types below are a strict
// subset that re-export from the existing mock module so we keep one source
// of truth for the shape.

import type { Run, RunStatus, SourceCloud, SourceArtifact } from "../_data/runs";

export type { Run, RunStatus, SourceCloud, SourceArtifact };

/** Returns the API base URL, or "" when running purely on mocks. */
export function apiBase(): string {
  // NEXT_PUBLIC_* env vars are inlined at build time. Strip a trailing slash
  // so callers can concatenate with paths beginning with "/".
  const raw = process.env.NEXT_PUBLIC_API_BASE_URL ?? "";
  return raw.replace(/\/+$/, "");
}

/** True when NEXT_PUBLIC_API_BASE_URL was provided at build time. */
export function isApiConfigured(): boolean {
  return apiBase().length > 0;
}

export interface VersionInfo {
  name: string;
  version: string;
  framework: string;
  phase: string;
}

export interface CreateRunRequest {
  sourceCloud: SourceCloud;
  prose?: string;
  sourceArtifact?: SourceArtifact;
  targetRegion?: string;
  title?: string;
  businessUseCase?: string;
  businessGoal?: string;
}

/** 409 Conflict payload returned when the API detects an identical recent run. */
export interface DuplicateRunInfo {
  duplicateOfRunId: string;
  duplicateOfTitle: string;
  duplicateCreatedAt: string;
}

class ApiError extends Error {
  constructor(public status: number, public body: string) {
    super(`API ${status}: ${body}`);
    this.name = "ApiError";
  }
}

/** Thrown by createRun when the server detects a duplicate within the dedup window. */
export class DuplicateRunError extends Error {
  constructor(public info: DuplicateRunInfo) {
    super(`Duplicate of run ${info.duplicateOfRunId}`);
    this.name = "DuplicateRunError";
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const base = apiBase();
  if (!base) {
    throw new Error(
      "API not configured. Set NEXT_PUBLIC_API_BASE_URL at build time.",
    );
  }
  // Only set Content-Type when we're sending a body — otherwise simple GETs
  // get upgraded to CORS preflight requests for no reason.
  const headers: Record<string, string> = { Accept: "application/json" };
  if (init?.body !== undefined && init.body !== null) {
    headers["Content-Type"] = "application/json";
  }
  const res = await fetch(`${base}${path}`, {
    ...init,
    headers: { ...headers, ...((init?.headers as Record<string, string>) ?? {}) },
  });
  if (!res.ok) {
    throw new ApiError(res.status, await res.text());
  }
  // 204 No Content
  if (res.status === 204) return undefined as T;
  return (await res.json()) as T;
}

/** GET /api/version — also used as the "is API up?" health probe. */
export function fetchVersion(): Promise<VersionInfo> {
  return request<VersionInfo>("/api/version");
}

/** GET /api/runs */
export function fetchRuns(): Promise<Run[]> {
  return request<Run[]>("/api/runs");
}

/** GET /api/runs/{id} — returns null on 404. */
export async function fetchRun(id: string): Promise<Run | null> {
  try {
    return await request<Run>(`/api/runs/${encodeURIComponent(id)}`);
  } catch (err) {
    if (err instanceof ApiError && err.status === 404) {
      return null;
    }
    throw err;
  }
}

/** POST /api/runs. Pass `force: true` to bypass the server's duplicate guard. */
export async function createRun(
  body: CreateRunRequest,
  options: { force?: boolean } = {},
): Promise<Run> {
  const path = options.force ? "/api/runs?force=true" : "/api/runs";
  try {
    return await request<Run>(path, {
      method: "POST",
      body: JSON.stringify(body),
    });
  } catch (err) {
    if (err instanceof ApiError && err.status === 409) {
      try {
        const parsed = JSON.parse(err.body) as Partial<DuplicateRunInfo> & {
          error?: string;
        };
        if (parsed.duplicateOfRunId) {
          throw new DuplicateRunError({
            duplicateOfRunId: parsed.duplicateOfRunId,
            duplicateOfTitle: parsed.duplicateOfTitle ?? "(untitled)",
            duplicateCreatedAt: parsed.duplicateCreatedAt ?? new Date().toISOString(),
          });
        }
      } catch (parseErr) {
        if (parseErr instanceof DuplicateRunError) throw parseErr;
        // fall through to rethrow original
      }
    }
    throw err;
  }
}

/** Per-artifact download endpoints (Bicep / Terraform / Mermaid `.mmd` / Visio MCP `.visio.json`). */
export type RunArtifactKind = "bicep" | "terraform" | "diagram" | "visio-spec";

/**
 * Absolute URL for a downloadable run artifact. Returns null when the API is
 * not configured; the UI can then fall back to client-side Blob downloads
 * built from the embedded mock content.
 */
export function runDownloadUrl(
  id: string,
  kind: RunArtifactKind,
): string | null {
  const base = apiBase();
  if (!base) return null;
  return `${base}/api/runs/${encodeURIComponent(id)}/${kind}`;
}
