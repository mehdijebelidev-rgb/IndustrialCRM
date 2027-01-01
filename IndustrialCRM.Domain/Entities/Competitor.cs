namespace IndustrialCRM.Domain.Entities;

public sealed class Competitor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public List<CompetitorSource> Sources { get; set; } = [];
}

public sealed class CompetitorSource
{
    public int Id { get; set; }
    public int CompetitorId { get; set; }
    public Competitor Competitor { get; set; } = null!;
    public string Url { get; set; } = "";
    public string CategorySlug { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public int IntervalMinutes { get; set; } = 15;
    public DateTime? LastAttemptUtc { get; set; }
    public DateTime? LastSuccessUtc { get; set; }
}

public sealed class CompetitorProduct
{
    public int Id { get; set; }
    public int SourceId { get; set; }
    public CompetitorSource Source { get; set; } = null!;
    public string ExternalKey { get; set; } = "";
    public string Title { get; set; } = "";
    public string Mill { get; set; } = "";
    public string Alias { get; set; } = "";
    public int Size { get; set; }
    public string Grade { get; set; } = "";
    public string Unit { get; set; } = "کیلوگرم";
    public string? Specifications { get; set; }
    public DateTime LastSeenUtc { get; set; }
    public bool Ignored { get; set; }
    public bool NeedsReview { get; set; }
    public ProductCompetitorMap? Map { get; set; }
    public List<CompetitorPriceHistory> Quotes { get; set; } = [];
}

public sealed class ProductCompetitorMap
{
    public int Id { get; set; }
    public int CompetitorProductId { get; set; }
    public CompetitorProduct CompetitorProduct { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public bool Automatic { get; set; }
    public bool TermsConfirmed { get; set; }
    public string ProductSignature { get; set; } = "";
    public string ApprovedBy { get; set; } = "";
    public DateTime ApprovedUtc { get; set; }
}

public sealed class CompetitorPriceHistory
{
    public int Id { get; set; }
    public int CompetitorProductId { get; set; }
    public CompetitorProduct CompetitorProduct { get; set; } = null!;
    public decimal? Price { get; set; }
    public decimal? MarketPrice { get; set; }
    public string Unit { get; set; } = "";
    public bool IncludesVat { get; set; }
    public DateTime PublishedUtc { get; set; }
    public DateTime FetchedUtc { get; set; }
}

public sealed class PriceSyncLog
{
    public int Id { get; set; }
    public int SourceId { get; set; }
    public CompetitorSource Source { get; set; } = null!;
    public DateTime AtUtc { get; set; }
    public int Count { get; set; }
    public string? Error { get; set; }
}
