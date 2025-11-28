namespace WeaviateBookstore.Models;

public class Book
{
    public int BookID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Authors { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public string ISBN { get; set; } = string.Empty;
    public string ISBN13 { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = string.Empty;
    public int NumPages { get; set; }
    public int RatingsCount { get; set; }
    public int TextReviewsCount { get; set; }
    public string PublicationDate { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
}

public class ConnectionConfig
{
    public string WeaviateUrl { get; set; } = string.Empty;
    public string WeaviateApiKey { get; set; } = string.Empty;
    public Dictionary<string, string> AdditionalHeaders { get; set; } = new();
}

public class SearchRequest
{
    public string Query { get; set; } = string.Empty;
    public string Mode { get; set; } = "similarity"; // similarity, keyword, hybrid, generative
    public int Limit { get; set; } = 10;
}

public class SearchResult
{
    public string Title { get; set; } = string.Empty;
    public string Authors { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public string Publisher { get; set; } = string.Empty;
    public string? GeneratedSummary { get; set; }
    public double? Score { get; set; }
    public double? Distance { get; set; }
}
