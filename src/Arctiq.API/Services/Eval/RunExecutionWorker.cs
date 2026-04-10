namespace Arctiq.API.Services.Eval;

/// <summary>
/// Hosted background service that dequeues run IDs and executes them.
/// Handles graceful shutdown via the cancellation token.
/// </summary>
public class RunExecutionWorker : BackgroundService
{
    private readonly RunExecutionQueue _queue;
    private readonly EvalExecutionService _executor;
    private readonly ILogger<RunExecutionWorker> _logger;

    public RunExecutionWorker(
        RunExecutionQueue queue,
        EvalExecutionService executor,
        ILogger<RunExecutionWorker> logger)
    {
        _queue = queue;
        _executor = executor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RunExecutionWorker started");

        await foreach (var runId in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await _executor.ExecuteAsync(runId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("RunExecutionWorker stopping — run {RunId} will be recovered on next startup", runId);
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error executing run {RunId}", runId);
            }
        }

        _logger.LogInformation("RunExecutionWorker stopped");
    }
}
