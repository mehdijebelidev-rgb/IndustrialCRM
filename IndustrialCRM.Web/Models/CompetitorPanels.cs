using IndustrialCRM.Domain.Entities;

namespace IndustrialCRM.Web.Models;

public record SourcePanel(List<CompetitorSource> Sources, List<PriceSyncLog> Logs);
public record MappingPanel(List<CompetitorSource> Sources, int SourceId,
    List<CompetitorProduct> Rows, List<Product> Catalog);

public static class PriceDisplay
{
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
    public static string Local(DateTime? time) => time is DateTime value
        ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(value, DateTimeKind.Utc), Tehran)
            .ToString("yyyy/MM/dd HH:mm", System.Globalization.CultureInfo.GetCultureInfo("fa-IR"))
        : "—";
}
