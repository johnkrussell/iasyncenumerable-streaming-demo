using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using CsvHelper;
using CsvHelper.Configuration;
using DataStreamingDemo.Models;
using DataStreamingDemo.Web.Mappings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DataStreamingDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IOptions<DemoOptions> _options;

    public ProductsController(IOptions<DemoOptions> options) => _options = options;

    [HttpGet("stream")]
    public async Task<IActionResult> StreamAll([FromServices] IWebHostEnvironment env, CancellationToken ct)
    {
        var filePath = Path.Combine(env.ContentRootPath, _options.Value.FilePath);
        if (filePath is null) return NoContent();

        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "application/x-ndjson; charset=utf-8";
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Accel-Buffering"] = "no";
        await Response.StartAsync(ct);

        try
        {
            await foreach (var product in StreamProductsFromFileAsync(filePath, ct))
            {
                try
                {
                    var json = JsonSerializer.Serialize(product);
                    await Response.WriteAsync(json, ct);
                    await Response.WriteAsync("\n", ct);
                    await Response.Body.FlushAsync(ct);
                }
                catch { return new EmptyResult(); }
            }
        }
        catch
        {
            return new EmptyResult();
        }

        return new EmptyResult();
    }

    [HttpGet("all")]
    public async Task<IActionResult> GetAll([FromServices] IWebHostEnvironment env, CancellationToken ct, [FromQuery] int? take = null)
    {
        var filePath = Path.Combine(env.ContentRootPath, _options.Value.FilePath);
        if (filePath is null || !Path.Exists(filePath)) return NoContent();

        var sw = Stopwatch.StartNew();
        var results = new List<Product>(take ?? 64_000);

        await foreach (var p in StreamProductsFromFileAsync(filePath, ct))
        {
            results.Add(p);
            if (take.HasValue && results.Count >= take.Value) break;
        }

        sw.Stop();
        Response.Headers["X-Elapsed-Milliseconds"] = sw.ElapsedMilliseconds.ToString();

        return Ok(results);
    }

    private static async IAsyncEnumerable<Product> StreamProductsFromFileAsync(string path, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1 << 20, useAsync: true);
        using var reader = new StreamReader(fs);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            DetectDelimiter = true,
            TrimOptions = TrimOptions.Trim
        });

        csv.Context.RegisterClassMap(ProductMap.Instance);

        await foreach (var record in csv.GetRecordsAsync<Product>(ct))
            yield return record;
    }
}