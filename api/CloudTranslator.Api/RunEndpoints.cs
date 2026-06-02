using CloudTranslator.Agents;
using CloudTranslator.Domain;
using CloudTranslator.Memory;

namespace CloudTranslator.Api;

/// <summary>
/// Maps <c>/api/runs</c> CRUD endpoints. Kept in its own static class so
/// Program.cs stays focused on host wiring.
/// </summary>
public static class RunEndpoints
{
    public static IEndpointRouteBuilder MapRunEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/runs").WithTags("Runs");

        group.MapGet("", async (IRunStore store, CancellationToken ct) =>
        {
            var runs = await store.ListAsync(ct);
            return Results.Ok(runs);
        }).WithName("ListRuns");

        group.MapGet("/{id}", async (string id, IRunStore store, CancellationToken ct) =>
        {
            var run = await store.GetAsync(id, ct);
            return run is null ? Results.NotFound() : Results.Ok(run);
        }).WithName("GetRun");

        // Per-artifact download endpoints — return the generated IaC / diagram
        // source as text/* with a Content-Disposition that triggers a Save As
        // dialog in the browser. Used by the "Download Bicep / Terraform /
        // Mermaid" buttons on the run detail page.
        group.MapGet("/{id}/bicep", async (string id, IRunStore store, CancellationToken ct) =>
        {
            var run = await store.GetAsync(id, ct);
            if (run is null) return Results.NotFound();
            var bytes = System.Text.Encoding.UTF8.GetBytes(run.Bicep);
            return Results.File(bytes, "text/plain; charset=utf-8", $"{id}.bicep");
        }).WithName("DownloadRunBicep");

        group.MapGet("/{id}/terraform", async (string id, IRunStore store, CancellationToken ct) =>
        {
            var run = await store.GetAsync(id, ct);
            if (run is null) return Results.NotFound();
            var bytes = System.Text.Encoding.UTF8.GetBytes(run.Terraform);
            return Results.File(bytes, "text/plain; charset=utf-8", $"{id}.tf");
        }).WithName("DownloadRunTerraform");

        group.MapGet("/{id}/diagram", async (string id, IRunStore store, CancellationToken ct) =>
        {
            var run = await store.GetAsync(id, ct);
            if (run is null) return Results.NotFound();
            if (string.IsNullOrEmpty(run.DiagramMermaid))
            {
                return Results.NotFound(new { error = "No diagram available for this run." });
            }
            var bytes = System.Text.Encoding.UTF8.GetBytes(run.DiagramMermaid);
            return Results.File(bytes, "text/plain; charset=utf-8", $"{id}.mmd");
        }).WithName("DownloadRunDiagram");

        // VisioMcpAgent output — the Mermaid graph rebound to the official
        // Azure icon pack, packaged as a Visio MCP server-ready JSON spec.
        // Consumed by the DeveshPrasad.visio-mcp-server VS Code extension.
        group.MapGet("/{id}/visio-spec", async (string id, IRunStore store, CancellationToken ct) =>
        {
            var run = await store.GetAsync(id, ct);
            if (run is null) return Results.NotFound();
            if (run.VisioSpec is null)
            {
                return Results.NotFound(new { error = "No Visio MCP spec available for this run." });
            }
            var json = System.Text.Json.JsonSerializer.Serialize(run.VisioSpec, RunJsonOptions.CreateDefault());
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);
            return Results.File(bytes, "application/json", $"{id}.visio.json");
        }).WithName("DownloadRunVisioSpec");

        group.MapPost("", async (
            RunRequest request,
            IRunOrchestrator orchestrator,
            IRunStore store,
            bool? force,
            CancellationToken ct) =>
        {
            if (request is null)
            {
                return Results.BadRequest(new { error = "Request body is required." });
            }

            // Duplicate detection — short-circuit if an identical request
            // produced a run within the last hour, unless the caller passed
            // ?force=true to confirm they really want a new copy.
            if (force != true)
            {
                var hash = StubRunOrchestrator.ComputeInputHash(request);
                var existing = await store.ListAsync(ct);
                var cutoff = DateTimeOffset.UtcNow.AddHours(-1);
                var match = existing.FirstOrDefault(r =>
                    r.InputHash == hash && r.CreatedAt >= cutoff);
                if (match is not null)
                {
                    return Results.Conflict(new
                    {
                        error = "A run with identical inputs was created within the last hour.",
                        duplicateOfRunId = match.Id,
                        duplicateOfTitle = match.Title,
                        duplicateCreatedAt = match.CreatedAt,
                        hint = "POST again with ?force=true to create a new run anyway.",
                    });
                }
            }

            try
            {
                var run = await orchestrator.StartAsync(request, ct);
                await store.AddAsync(run, ct);
                return Results.Created($"/api/runs/{run.Id}", run);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        }).WithName("CreateRun");

        return app;
    }
}
