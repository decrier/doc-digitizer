using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace IngestionApi;

public class DocumentWorker : BackgroundService
{
    private readonly ConcurrentQueue<Guid> _queue;
    private readonly ConcurrentDictionary<Guid, DocumentJob> _jobs;

    public DocumentWorker(
        ConcurrentQueue<Guid> queue, 
        ConcurrentDictionary<Guid, DocumentJob> jobs)
    {
        _queue = queue;
        _jobs = jobs;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (_queue.TryDequeue(out var jobId))
            {
                _jobs[jobId] = "Processing";
                await Task.Delay(6000, stoppingToken);
                _jobs[jobId] = "Completed";
            }
        }

        await Task.Delay(500, stoppingToken);
    }
}