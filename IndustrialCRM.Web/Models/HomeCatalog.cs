using IndustrialCRM.Application.Services;
using IndustrialCRM.Domain.Entities;

namespace IndustrialCRM.Web.Models;

public sealed record SteelQuote(RebarPriceRow Row, decimal? Amount, DateTime? Published);
public sealed record HomeCatalog(IReadOnlyList<Product> Featured, IReadOnlyList<SteelQuote> Quotes,
    IReadOnlySet<string> AvailableSteelGroups);
