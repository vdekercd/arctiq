using Arctiq.API.Services.Eval;

namespace Arctiq.API.Tests.Services.Eval;

public class RunExecutionQueueTests
{
    [Fact]
    public async Task Enqueue_And_ReadAll_ReturnsItems()
    {
        var queue = new RunExecutionQueue();
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();

        queue.Enqueue(id1);
        queue.Enqueue(id2);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var items = new List<Guid>();

        await foreach (var id in queue.ReadAllAsync(cts.Token))
        {
            items.Add(id);
            if (items.Count == 2) break;
        }

        Assert.Equal(2, items.Count);
        Assert.Equal(id1, items[0]);
        Assert.Equal(id2, items[1]);
    }

    [Fact]
    public void Enqueue_MultipleItems_DoesNotBlock()
    {
        var queue = new RunExecutionQueue();

        for (int i = 0; i < 100; i++)
            queue.Enqueue(Guid.NewGuid());

        // No assertion needed — test passes if it doesn't hang
    }

    [Fact]
    public async Task ReadAll_RespectsOrdering()
    {
        var queue = new RunExecutionQueue();
        var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToList();

        foreach (var id in ids)
            queue.Enqueue(id);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var results = new List<Guid>();

        await foreach (var id in queue.ReadAllAsync(cts.Token))
        {
            results.Add(id);
            if (results.Count == 5) break;
        }

        Assert.Equal(ids, results);
    }

    [Fact]
    public async Task ReadAll_CancellationStopsReading()
    {
        var queue = new RunExecutionQueue();
        queue.Enqueue(Guid.NewGuid());

        using var cts = new CancellationTokenSource();
        var items = new List<Guid>();

        try
        {
            await foreach (var id in queue.ReadAllAsync(cts.Token))
            {
                items.Add(id);
                await cts.CancelAsync();
            }
        }
        catch (OperationCanceledException) { /* expected */ }

        Assert.Single(items);
    }
}
