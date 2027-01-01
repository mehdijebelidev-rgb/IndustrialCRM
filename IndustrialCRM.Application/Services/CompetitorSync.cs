using System.Text.Json;
using IndustrialCRM.Infrastructure.CompetitorScrapers;
using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IndustrialCRM.Application.Services;

public sealed class CompetitorSync(CrmDbContext db, IEnumerable<ICompetitorScraper> readers,
    MappingService matching, ILogger<CompetitorSync> logger)
{
    // The timer and manual refresh share one writer. Never keep a SQLite transaction open during HTTP.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task<string> Run(int sourceId, bool manual, CancellationToken ct)
    {
        if (!await Gate.WaitAsync(0, ct)) return "دریافت قیمت در حال اجراست.";
        try
        {
            var source = await db.CompetitorSources.Include(s => s.Competitor)
                .SingleOrDefaultAsync(s => s.Id == sourceId, ct);
            if (source == null || !source.Enabled || !source.Competitor.Enabled) return "منبع غیرفعال است.";
            var now = DateTime.UtcNow;
            if (source.LastAttemptUtc > now.AddSeconds(manual ? -30 : -60 * source.IntervalMinutes))
                return "هنوز زمان دریافت مجدد نرسیده است.";
            var reader = readers.SingleOrDefault(r => r.Url == source.Url);
            if (reader == null) return "دریافت‌کننده برای این منبع تعریف نشده است.";
            var page = Ahan100Catalog.Find(source.Url);
            if (page != null && page.Slug != source.CategorySlug) return "گروه منبع با آدرس آن مطابقت ندارد.";
            IReadOnlyList<SourceQuote> rows;
            try
            {
                rows = await reader.FetchAsync(ct);
                if (rows.Count == 0) throw new InvalidDataException("No prices found");
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(e, "Failed to fetch source {SourceId}", sourceId);
                var reason = e is HttpRequestException or TaskCanceledException
                    ? "ارتباط با منبع برقرار نشد." : "ساختار قیمت‌ها قابل تشخیص نیست.";
                source.LastAttemptUtc = now;
                db.PriceSyncLogs.Add(new() { SourceId = sourceId, AtUtc = now, Error = reason });
                await db.SaveChangesAsync(ct);
                return reason + " آخرین اطلاعات حفظ شد.";
            }

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var items = await db.CompetitorProducts.Include(i => i.Map)
                .Where(i => i.SourceId == sourceId).ToDictionaryAsync(i => i.ExternalKey, ct);
            var last = await db.CompetitorPriceHistory.AsNoTracking()
                .Where(q => q.CompetitorProduct.SourceId == sourceId)
                .GroupBy(q => q.CompetitorProductId).Select(g => g.OrderByDescending(x => x.Id).First())
                .ToDictionaryAsync(q => q.CompetitorProductId, ct);
            var current = new List<CompetitorProduct>();
            foreach (var row in rows)
            {
                if (!items.TryGetValue(row.Key, out var item))
                {
                    item = new() { SourceId = sourceId, ExternalKey = row.Key };
                    db.CompetitorProducts.Add(item);
                }
                var previous = RebarMatching.Identity(item);
                item.Title = row.Title;
                item.Alias = row.Alias;
                item.Size = row.Size;
                item.Grade = row.Grade;
                item.Mill = row.Mill;
                item.Unit = row.Unit;
                item.Specifications = row.Specifications == null ? null :
                    JsonSerializer.Serialize(row.Specifications.OrderBy(p => p.Key, StringComparer.Ordinal)
                        .ToDictionary(p => p.Key, p => p.Value));
                item.LastSeenUtc = now;
                current.Add(item);
                var changed = item.Id != 0 && previous != RebarMatching.Identity(item);
                if (changed) item.NeedsReview = true;
                if (last.TryGetValue(item.Id, out var old))
                {
                    if (old.IncludesVat != row.IncludesVat && item.Map != null) item.Map.TermsConfirmed = false;
                    if (!changed && old.PublishedUtc == row.PublishedUtc && old.Price == row.Price &&
                        old.Unit == row.Unit && old.MarketPrice == row.Market && old.IncludesVat == row.IncludesVat) continue;
                }
                item.Quotes.Add(new()
                {
                    Price = row.Price, MarketPrice = row.Market, Unit = row.Unit,
                    IncludesVat = row.IncludesVat, PublishedUtc = row.PublishedUtc, FetchedUtc = now
                });
            }
            var matches = await matching.AutoMatch(current, ct);
            if (page != null)
                matches += await matching.ImportAhan100(current, ct);
            source.LastAttemptUtc = source.LastSuccessUtc = now;
            db.PriceSyncLogs.Add(new() { SourceId = sourceId, AtUtc = now, Count = rows.Count });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return $"{rows.Count} ردیف دریافت شد. {matches} اتصال خودکار جدید.";
        }
        finally { Gate.Release(); }
    }
}
