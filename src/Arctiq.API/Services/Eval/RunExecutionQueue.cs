using System.Threading.Channels;

namespace Arctiq.API.Services.Eval;

/// <summary>
/// In-memory queue of run IDs waiting to be executed.
/// </summary>
public class RunExecutionQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    public void Enqueue(Guid runId) => _channel.Writer.TryWrite(runId);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}
