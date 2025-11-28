using Microsoft.AspNetCore.Mvc;
using WeaviateBookstore.Models;
using WeaviateBookstore.Services;
using System.Text.Json;

namespace WeaviateBookstore.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WeaviateController : ControllerBase
{
    private readonly WeaviateService _weaviateService;
    private readonly IWebHostEnvironment _env;

    public WeaviateController(WeaviateService weaviateService, IWebHostEnvironment env)
    {
        _weaviateService = weaviateService;
        _env = env;
    }

    [HttpPost("connect")]
    public async Task<IActionResult> Connect([FromBody] ConnectionConfig config)
    {
        Console.WriteLine("=== Connect API Called ===");
        Console.WriteLine($"URL: {config?.WeaviateUrl}");
        Console.WriteLine($"API Key: {(string.IsNullOrEmpty(config?.WeaviateApiKey) ? "Empty" : "Provided")}");
        Console.WriteLine($"Headers: {config?.AdditionalHeaders?.Count ?? 0}");

        try
        {
            if (config == null)
            {
                return BadRequest(new { error = "Configuration is null" });
            }

            if (string.IsNullOrWhiteSpace(config.WeaviateUrl))
            {
                return BadRequest(new { error = "Weaviate URL is required" });
            }

            Console.WriteLine("Creating client...");
            var client = _weaviateService.CreateClient(config);

            Console.WriteLine("Testing connection...");
            var isReady = await _weaviateService.TestConnection(client);
            Console.WriteLine($"Connection ready: {isReady}");

            if (!isReady)
            {
                return BadRequest(new { error = "Could not connect to Weaviate instance. Please check URL and API key." });
            }

            // Store client in session
            var sessionId = Guid.NewGuid().ToString();
            _weaviateService.StoreClient(sessionId, client);
            HttpContext.Session.SetString("WeaviateSessionId", sessionId);

            // Store config in session for later use
            HttpContext.Session.SetString("WeaviateConfig", JsonSerializer.Serialize(config));

            Console.WriteLine("Connection successful!");
            return Ok(new { success = true, sessionId, message = "Connected successfully" });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("create-collection")]
    public async Task<IActionResult> CreateCollection()
    {
        try
        {
            var sessionId = HttpContext.Session.GetString("WeaviateSessionId");
            if (string.IsNullOrEmpty(sessionId))
            {
                return BadRequest(new { error = "No active session. Please connect first." });
            }

            var client = _weaviateService.GetClient(sessionId);
            if (client == null)
            {
                return BadRequest(new { error = "Client not found. Please reconnect." });
            }

            await _weaviateService.CreateBookCollection(client);

            return Ok(new { success = true, message = "Book collection created successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("import-data")]
    public async Task<IActionResult> ImportData()
    {
        try
        {
            var sessionId = HttpContext.Session.GetString("WeaviateSessionId");
            if (string.IsNullOrEmpty(sessionId))
            {
                return BadRequest(new { error = "No active session. Please connect first." });
            }

            var client = _weaviateService.GetClient(sessionId);
            if (client == null)
            {
                return BadRequest(new { error = "Client not found. Please reconnect." });
            }

            var csvPath = Path.Combine(_env.ContentRootPath, "books.csv");
            if (!System.IO.File.Exists(csvPath))
            {
                return BadRequest(new { error = "books.csv file not found in the root directory" });
            }

            var count = await _weaviateService.ImportBooksFromCsv(client, csvPath, maxRows: 100);

            return Ok(new { success = true, count, message = $"Imported {count} books successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] SearchRequest request)
    {
        try
        {
            var sessionId = HttpContext.Session.GetString("WeaviateSessionId");
            if (string.IsNullOrEmpty(sessionId))
            {
                return BadRequest(new { error = "No active session. Please connect first." });
            }

            var client = _weaviateService.GetClient(sessionId);
            if (client == null)
            {
                return BadRequest(new { error = "Client not found. Please reconnect." });
            }

            List<SearchResult> results = request.Mode.ToLower() switch
            {
                "similarity" => await _weaviateService.SearchSimilarity(client, request.Query, request.Limit),
                "keyword" => await _weaviateService.SearchKeyword(client, request.Query, request.Limit),
                "hybrid" => await _weaviateService.SearchHybrid(client, request.Query, request.Limit),
                "generative" => await _weaviateService.SearchGenerative(client, request.Query, request.Limit),
                _ => throw new ArgumentException("Invalid search mode")
            };

            return Ok(new { success = true, results });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
