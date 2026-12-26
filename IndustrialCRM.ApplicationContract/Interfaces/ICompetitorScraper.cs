namespace IndustrialCRM.ApplicationContract.Interfaces;

public record SourceQuote(string Key, string Title, string Mill, string Alias, int Size, string Grade,
    decimal? Price, decimal? Market, bool IncludesVat, DateTime PublishedUtc);

public interface ICompetitorScraper
{
    string Url { get; }
    Task<IReadOnlyList<SourceQuote>> FetchAsync(CancellationToken token);
}
