using Weaviate.Client;
using Weaviate.Client.Models;
using Weaviate.Client.Models.Generative;
using WeaviateBookstore.Models;
using System.Collections.Concurrent;
using CsvHelper;
using System.Globalization;

namespace WeaviateBookstore.Services;

public class WeaviateService
{
    private readonly ConcurrentDictionary<string, WeaviateClient> _clients = new();
    private const string CollectionName = "Book";

    public WeaviateClient CreateClient(ConnectionConfig config)
    {
        try
        {
            // Normalize URL - add scheme if missing
            var url = config.WeaviateUrl.Trim();
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                // Default to https for URLs without scheme (cloud instances)
                url = "https://" + url;
            }

            var uri = new Uri(url);
            var host = uri.Host;
            var scheme = uri.Scheme;
            var isSecure = scheme == "https";

            // Determine ports
            ushort restPort;
            ushort grpcPort;

            if (uri.Port > 0 && uri.Port <= 65535)
            {
                // Port explicitly specified in URL
                restPort = (ushort)uri.Port;
                // For gRPC, use default 50051 or calculate based on REST port
                grpcPort = restPort == 8080 ? (ushort)50051 : (ushort)(restPort + 1000);
            }
            else
            {
                // No port specified, use defaults
                restPort = isSecure ? (ushort)443 : (ushort)8080;
                grpcPort = isSecure ? (ushort)443 : (ushort)50051;
            }

            var clientConfig = new ClientConfiguration
            {
                UseSsl = isSecure,
                RestAddress = host,
                RestPort = restPort,
                GrpcAddress = host,
                GrpcPort = grpcPort,
                Credentials = !string.IsNullOrEmpty(config.WeaviateApiKey)
                    ? Auth.ApiKey(config.WeaviateApiKey)
                    : null,
                Headers = config.AdditionalHeaders
            };

            var client = new WeaviateClient(clientConfig);

            // Store client with session ID for later use
            var sessionId = Guid.NewGuid().ToString();
            _clients[sessionId] = client;

            return client;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to create Weaviate client: {ex.Message}", ex);
        }
    }

    public async Task<bool> TestConnection(WeaviateClient client)
    {
        try
        {
            return await client.IsReady();
        }
        catch
        {
            return false;
        }
    }

    public async Task CreateBookCollection(WeaviateClient client)
    {
        // Check if collection already exists
        if (await client.Collections.Exists(CollectionName))
        {
            await client.Collections.Delete(CollectionName);
        }

        // Create collection with text2vec-transformers (or none if not available)
        await client.Collections.Create(new CollectionConfig
        {
            Name = CollectionName,
            VectorConfig = new VectorConfigList
            {
                new VectorConfig("default", new Vectorizer.Text2VecWeaviate())
            },
            Properties =
            [
                Property.Int("bookID"),
                Property.Text("title", indexFilterable: true, indexSearchable: true),
                Property.Text("authors", indexFilterable: true, indexSearchable: true),
                Property.Number("averageRating"),
                Property.Text("isbn"),
                Property.Text("isbn13"),
                Property.Text("languageCode"),
                Property.Int("numPages"),
                Property.Int("ratingsCount"),
                Property.Int("textReviewsCount"),
                Property.Text("publicationDate"),
                Property.Text("publisher", indexFilterable: true, indexSearchable: true),
            ]
        });
    }

    public async Task<int> ImportBooksFromCsv(WeaviateClient client, string csvPath, int maxRows = 100)
    {
        var collection = client.Collections.Use(CollectionName);
        var batch = new List<object>();
        int count = 0;

        using var reader = new StreamReader(csvPath);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        csv.Read();
        csv.ReadHeader();

        while (csv.Read() && count < maxRows)
        {
            try
            {
                var book = new
                {
                    bookID = csv.GetField<int>("bookID"),
                    title = csv.GetField<string>("title") ?? "",
                    authors = csv.GetField<string>("authors") ?? "",
                    averageRating = csv.GetField<double>("average_rating"),
                    isbn = csv.GetField<string>("isbn") ?? "",
                    isbn13 = csv.GetField<string>("isbn13") ?? "",
                    languageCode = csv.GetField<string>("language_code") ?? "",
                    numPages = csv.GetField<int>("num_pages"),
                    ratingsCount = csv.GetField<int>("ratings_count"),
                    textReviewsCount = csv.GetField<int>("text_reviews_count"),
                    publicationDate = csv.GetField<string>("publication_date") ?? "",
                    publisher = csv.GetField<string>("publisher") ?? ""
                };

                batch.Add(book);
                count++;

                // Batch insert every 50 items
                if (batch.Count >= 50)
                {
                    await collection.Data.InsertMany(batch);
                    batch.Clear();
                }
            }
            catch
            {
                // Skip rows with errors
                continue;
            }
        }

        // Insert remaining items
        if (batch.Any())
        {
            await collection.Data.InsertMany(batch);
        }

        return count;
    }

    public async Task<List<SearchResult>> SearchSimilarity(WeaviateClient client, string query, int limit = 10)
    {
        var collection = client.Collections.Use(CollectionName);
        var response = await collection.Query.NearText(
            query,
            limit: (uint)limit,
            returnMetadata: MetadataOptions.Distance
        );

        return response.Objects.Select(o =>
        {
            var props = o.Properties as IDictionary<string, object>;
            return new SearchResult
            {
                Title = props?["title"]?.ToString() ?? "",
                Authors = props?["authors"]?.ToString() ?? "",
                AverageRating = Convert.ToDouble(props?["averageRating"] ?? 0),
                Publisher = props?["publisher"]?.ToString() ?? "",
                Distance = o.Metadata.Distance
            };
        }).ToList();
    }

    public async Task<List<SearchResult>> SearchKeyword(WeaviateClient client, string query, int limit = 10)
    {
        var collection = client.Collections.Use(CollectionName);
        var response = await collection.Query.BM25(
            query,
            limit: (uint)limit,
            returnMetadata: MetadataOptions.Score
        );

        return response.Objects.Select(o =>
        {
            var props = o.Properties as IDictionary<string, object>;
            return new SearchResult
            {
                Title = props?["title"]?.ToString() ?? "",
                Authors = props?["authors"]?.ToString() ?? "",
                AverageRating = Convert.ToDouble(props?["averageRating"] ?? 0),
                Publisher = props?["publisher"]?.ToString() ?? "",
                Score = o.Metadata.Score
            };
        }).ToList();
    }

    public async Task<List<SearchResult>> SearchHybrid(WeaviateClient client, string query, int limit = 10)
    {
        var collection = client.Collections.Use(CollectionName);
        var response = await collection.Query.Hybrid(
            query,
            limit: (uint)limit,
            alpha: 0.5f,
            returnMetadata: MetadataOptions.Score
        );

        return response.Objects.Select(o =>
        {
            var props = o.Properties as IDictionary<string, object>;
            return new SearchResult
            {
                Title = props?["title"]?.ToString() ?? "",
                Authors = props?["authors"]?.ToString() ?? "",
                AverageRating = Convert.ToDouble(props?["averageRating"] ?? 0),
                Publisher = props?["publisher"]?.ToString() ?? "",
                Score = o.Metadata.Score
            };
        }).ToList();
    }

    public async Task<List<SearchResult>> SearchGenerative(WeaviateClient client, string query, int limit = 10)
    {
        var collection = client.Collections.Use(CollectionName);

        var response = await collection.Generate.NearText(
            query,
            limit: (uint)limit,
            returnMetadata: MetadataOptions.Distance,
            prompt: new SinglePrompt
            {
                Prompt = "Summarize this book in one sentence: {title} by {authors}"
            }
        );

        return response.Objects.Select(o =>
        {
            var props = o.Properties as IDictionary<string, object>;
            return new SearchResult
            {
                Title = props?["title"]?.ToString() ?? "",
                Authors = props?["authors"]?.ToString() ?? "",
                AverageRating = Convert.ToDouble(props?["averageRating"] ?? 0),
                Publisher = props?["publisher"]?.ToString() ?? "",
                Distance = o.Metadata.Distance,
                GeneratedSummary = o.Generative?.Values.FirstOrDefault()?.ToString()
            };
        }).ToList();
    }

    public WeaviateClient? GetClient(string sessionId)
    {
        _clients.TryGetValue(sessionId, out var client);
        return client;
    }

    public void StoreClient(string sessionId, WeaviateClient client)
    {
        _clients[sessionId] = client;
    }
}
