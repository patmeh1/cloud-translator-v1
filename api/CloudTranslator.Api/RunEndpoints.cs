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

        group.MapPost("", async (
            RunRequest request,
            IRunOrchestrator orchestrator,
            IRunStore store,
            CancellationToken ct) =>
        {
            if (request is null)
            {
                return Results.BadRequest(new { error = "Request body is required." });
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
