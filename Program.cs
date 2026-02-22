using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using IngestionApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton(new ConcurrentDictionary<Guid, DocumentJob>());
builder.Services.AddSingleton(new ConcurrentQueue<Guid>());
builder.Services.AddHostedService<DocumentWorker>();

var app = builder.Build();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/ping", () =>
{
    return new 
    { 
        status = "OK", 
        time = DateTime.UtcNow,
        version = "1.0"
    };
});

app.MapGet("/hello/{name}", (string name) =>
{
    return $"Hello, {name}!";
});

app.MapPost("/documents", (CreateDocumentRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.FileName))
        return Results.BadRequest("fileName is required");

    if (string.IsNullOrWhiteSpace(request.DocumentType))
        return Results.BadRequest("documentType is required");

    if (string.IsNullOrWhiteSpace(request.Content))
        return Results.BadRequest("content is required");

    return Results.Ok(new
        {
            receivedFile = request.FileName, 
            type = request.DocumentType, 
            text = request.Content
        });
});

app.MapPost("/documents", (ConcurrentDictionary<Guid, DocumentJob> jobs,
    ConcurrentQueue<Guid> queue) =>
{
    var job = new DocumentJob
    {
        Id = Guid.NewGuid(),
        Status = "Queued"
    };
    
    jobs[job.Id] = job;
    queue.Enqueue(job.Id);
    
    return Results.Created($"/documents/{job.Id}", new { job.Id, job.Status});
});

app.MapGet("/documents/{id:guid}", (Guid id, ConcurrentDictionary<Guid, DocumentJob> jobs) =>
{
    if (!jobs.TryGetValue(id, out var status))
        return Results.NotFound();

    return Results.Ok(new { id, status });
});

app.Run();


record CreateDocumentRequest(string FileName, string DocumentType, string Content);

public class DocumentJob
{
    public Guid Id { get; init; }
    public string Status { get; set; } = "Queued";
    
    public string? ExtractedAddress { get; set; }
    public string? ExtractedYear { get; set; }
}