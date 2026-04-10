using System.Text.Json;
using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Crypto;
using Microsoft.EntityFrameworkCore;

namespace Arctiq.API.Services.Eval;

public class EvalExecutionService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EvalExecutionService> _logger;

    public EvalExecutionService(IServiceScopeFactory scopeFactory, ILogger<EvalExecutionService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(Guid runId, CancellationToken ct)
    {
        _logger.LogInformation("Starting eval execution for run {RunId}", runId);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db     = scope.ServiceProvider.GetRequiredService<ArctiqDbContext>();
            var crypto = scope.ServiceProvider.GetRequiredService<EncryptionService>();
            var llm    = scope.ServiceProvider.GetRequiredService<LlmProviderClient>();

            // Load run with everything needed
            var run = await db.Runs
                .Include(r => r.Provider)
                .Include(r => r.Skill)
                    .ThenInclude(s => s.EvalSuite!)
                    .ThenInclude(es => es.Cases)
                    .ThenInclude(c => c.Assertions)
                .Include(r => r.Skill)
                    .ThenInclude(s => s.Versions)
                .FirstOrDefaultAsync(r => r.Id == runId, ct);

            if (run is null)
            {
                _logger.LogWarning("Run {RunId} not found", runId);
                return;
            }

            var cases = run.Skill.EvalSuite?.Cases.OrderBy(c => c.DisplayOrder).ToList() ?? [];
            if (cases.Count == 0)
            {
                _logger.LogWarning("Run {RunId}: no eval cases found", runId);
                await MarkRunFinished(db, run, RunStatus.Completed, ct);
                return;
            }

            _logger.LogInformation("Run {RunId}: {CaseCount} case(s) to evaluate on {Provider}/{Model}",
                runId, cases.Count, run.Provider.DisplayName, run.Model);

            var provider    = run.Provider;
            var apiKey      = provider.EncryptedApiKey is not null ? crypto.Decrypt(provider.EncryptedApiKey) : null;
            var baseUrl     = provider.BaseUrl;
            var providerType = provider.ProviderType;
            var model       = run.Model;

            // Load the skill's latest version as system prompt
            var latestVersion = run.Skill.LatestVersionId is not null
                ? run.Skill.Versions.FirstOrDefault(v => v.Id == run.Skill.LatestVersionId)
                : run.Skill.Versions.OrderByDescending(v => v.VersionNumber).FirstOrDefault();
            var systemPrompt = latestVersion?.SkillMdBody;

            if (systemPrompt is not null)
                _logger.LogInformation("Run {RunId}: using skill version {Version} as system prompt ({Chars} chars)",
                    runId, latestVersion!.VersionNumber, systemPrompt.Length);
            else
                _logger.LogWarning("Run {RunId}: no skill version found, running without system prompt", runId);

            // Seed RunCaseResult rows (idempotent)
            foreach (var c in cases)
            {
                if (!await db.RunCaseResults.AnyAsync(r => r.RunId == runId && r.CaseId == c.Id, ct))
                {
                    db.RunCaseResults.Add(new RunCaseResult { RunId = runId, CaseId = c.Id });
                }
            }
            await db.SaveChangesAsync(ct);

            // Execute each case sequentially
            double totalRunCost = 0;
            double totalRunLatency = 0;
            int completedCases = 0;

            foreach (var evalCase in cases)
            {
                // Check if run was cancelled
                var currentRun = await db.Runs.FindAsync([runId], ct);
                if (currentRun?.Status != RunStatus.Running) break;

                var caseResult = await db.RunCaseResults
                    .FirstAsync(r => r.RunId == runId && r.CaseId == evalCase.Id, ct);

                // Skip cases already completed (resume after crash/restart)
                if (caseResult.Status is CaseResultStatus.Done or CaseResultStatus.Failed)
                {
                    _logger.LogInformation("Run {RunId}: skipping case [{Order}] {Name} (already {Status})",
                        runId, evalCase.DisplayOrder + 1, evalCase.Name, caseResult.Status);
                    completedCases++;
                    continue;
                }

                // Mark as running
                caseResult.Status = CaseResultStatus.Running;
                await db.SaveChangesAsync(ct);

                try
                {
                    _logger.LogInformation("Run {RunId}: [{Order}/{Total}] starting case {Name}",
                        runId, evalCase.DisplayOrder + 1, cases.Count, evalCase.Name);

                    // Call the LLM with the skill as system prompt
                    var llmResponse = await llm.CompleteAsync(
                        providerType, apiKey, baseUrl, model, evalCase.Prompt, ct, systemPrompt);

                    _logger.LogInformation("Run {RunId}: [{Order}/{Total}] LLM responded in {Latency:F2}s (~${Cost:F4})",
                        runId, evalCase.DisplayOrder + 1, cases.Count,
                        llmResponse.LatencySeconds, llmResponse.CostDollars);

                    // Judge each assertion
                    var assertions = evalCase.Assertions.OrderBy(a => a.DisplayOrder).ToList();
                    double totalWeight = assertions.Sum(a => a.Weight);
                    double passedWeight = 0;
                    var assertionResults = new List<AssertionResult>();

                    foreach (var assertion in assertions)
                    {
                        var passed = await JudgeAssertionAsync(
                            llm, providerType, apiKey, baseUrl, model,
                            llmResponse.Text, assertion.Text, ct);

                        if (passed) passedWeight += assertion.Weight;
                        assertionResults.Add(new AssertionResult(assertion.Text, passed));

                        _logger.LogInformation("Run {RunId}: [{Order}/{Total}] assertion \"{Assertion}\" → {Result}",
                            runId, evalCase.DisplayOrder + 1, cases.Count,
                            assertion.Text, passed ? "PASS" : "FAIL");
                    }

                    var score = totalWeight > 0 ? passedWeight / totalWeight : 1.0;

                    caseResult.Status                = CaseResultStatus.Done;
                    caseResult.LlmResponse           = llmResponse.Text;
                    caseResult.Score                 = Math.Round(score * 100, 1);
                    caseResult.LatencySeconds        = Math.Round(llmResponse.LatencySeconds, 2);
                    caseResult.CostDollars           = Math.Round(llmResponse.CostDollars, 4);
                    caseResult.AssertionResultsJson  = JsonSerializer.Serialize(assertionResults);

                    totalRunCost    += llmResponse.CostDollars;
                    totalRunLatency += llmResponse.LatencySeconds;
                    completedCases++;

                    _logger.LogInformation("Run {RunId}: [{Order}/{Total}] case {Name} done — score {Score:F1}%",
                        runId, evalCase.DisplayOrder + 1, cases.Count, evalCase.Name, score * 100);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Run {RunId}: [{Order}/{Total}] case {Name} failed",
                        runId, evalCase.DisplayOrder + 1, cases.Count, evalCase.Name);
                    caseResult.Status       = CaseResultStatus.Failed;
                    caseResult.ErrorMessage = ex.Message;
                    completedCases++;
                }

                await db.SaveChangesAsync(ct);
            }

            // Mark run as completed or failed depending on case results
            var finalRun = await db.Runs.FindAsync([runId], ct);
            if (finalRun?.Status == RunStatus.Running)
            {
                var hasFailures = await db.RunCaseResults
                    .AnyAsync(r => r.RunId == runId && r.Status == CaseResultStatus.Failed, ct);
                var finalStatus = hasFailures ? RunStatus.Failed : RunStatus.Completed;
                await MarkRunFinished(db, finalRun, finalStatus, ct);
            }

            _logger.LogInformation(
                "Run {RunId} finished — {Completed}/{Total} case(s), total latency {Latency:F2}s, estimated cost ${Cost:F4}",
                runId, completedCases, cases.Count, totalRunLatency, totalRunCost);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Run {RunId} execution failed", runId);
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ArctiqDbContext>();
            var run = await db.Runs.FindAsync([runId]);
            if (run is not null) await MarkRunFinished(db, run, RunStatus.Failed, ct);
        }
    }

    private static async Task MarkRunFinished(ArctiqDbContext db, Run run, string status, CancellationToken ct)
    {
        run.Status = status;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Uses the same LLM as a judge to evaluate a single assertion.
    /// Returns true if the assertion is satisfied.
    /// </summary>
    private static async Task<bool> JudgeAssertionAsync(
        LlmProviderClient llm,
        string providerType, string? apiKey, string? baseUrl, string model,
        string llmResponse, string assertionText,
        CancellationToken ct)
    {
        var judgePrompt = $"""
            You are a strict evaluator. Answer YES or NO only — no explanation.

            Assertion: {assertionText}

            Response to evaluate:
            {llmResponse}

            Does the response satisfy the assertion? Answer YES or NO:
            """;

        try
        {
            var result = await llm.CompleteAsync(providerType, apiKey, baseUrl, model, judgePrompt, ct);
            return result.Text.Trim().StartsWith("YES", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}

public record AssertionResult(string Text, bool Passed);
