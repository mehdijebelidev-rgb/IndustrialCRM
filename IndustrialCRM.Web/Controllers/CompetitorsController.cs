using IndustrialCRM.Application.Services;
using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Infrastructure.Persistence;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
[AutoValidateAntiforgeryToken]
public sealed class CompetitorsController(CrmDbContext db, CompetitorSync sync, MappingService matcher) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var sources = await db.CompetitorSources.AsNoTracking().Include(s => s.Competitor).ToListAsync(ct);
        var logs = await db.PriceSyncLogs.AsNoTracking().Include(l => l.Source).ThenInclude(s => s.Competitor)
            .OrderByDescending(l => l.Id).Take(25).ToListAsync(ct);
        return View(new SourcePanel(sources, logs));
    }

    [HttpPost]
    public async Task<IActionResult> Settings(int id, string name, int minutes, bool enabled, bool siteEnabled, CancellationToken ct)
    {
        var source = await db.CompetitorSources.Include(s => s.Competitor).SingleOrDefaultAsync(s => s.Id == id, ct);
        if (source == null) return NotFound();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(name) || name.Length > 60 || minutes is < 5 or > 1440)
            TempData["Notice"] = "نام و فاصلهٔ زمانی ۵ تا ۱۴۴۰ دقیقه را بررسی کنید.";
        else
        {
            source.Competitor.Name = name.Trim();
            source.Competitor.Enabled = siteEnabled;
            source.Enabled = enabled;
            source.IntervalMinutes = minutes;
            await db.SaveChangesAsync(ct);
            TempData["Notice"] = "تنظیمات ذخیره شد.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Refresh(int id, CancellationToken ct)
    {
        TempData["Notice"] = await sync.Run(id, true, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Mapping(int sourceId = 1, CancellationToken ct = default)
    {
        var sources = await db.CompetitorSources.Include(s => s.Competitor).ToListAsync(ct);
        if (sources.All(s => s.Id != sourceId)) return NotFound();
        var catalog = await matcher.Catalog(ct, sources.Single(s => s.Id == sourceId).CategorySlug);
        var rows = await db.CompetitorProducts.Where(i => i.SourceId == sourceId)
            .Include(i => i.Map!).ThenInclude(m => m.Product).ThenInclude(p => p.Category)
            .Include(i => i.Map!).ThenInclude(m => m.Product).ThenInclude(p => p.Attributes)
            .Include(i => i.Quotes.OrderByDescending(q => q.Id).Take(1))
            .OrderBy(i => i.Mill).ThenBy(i => i.Size).ThenBy(i => i.Grade).ToListAsync(ct);
        return View(new MappingPanel(sources, sourceId, rows, catalog));
    }

    [HttpPost]
    public async Task<IActionResult> Auto(int sourceId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.CompetitorProducts.Include(i => i.Source).Include(i => i.Map)
            .Where(i => i.SourceId == sourceId && i.LastSeenUtc == i.Source.LastSuccessUtc).ToListAsync(ct);
        var count = await matcher.AutoMatch(rows, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["Notice"] = $"{count} اتصال خودکار جدید ثبت شد.";
        return RedirectToAction(nameof(Mapping), new { sourceId });
    }

    [HttpPost]
    public async Task<IActionResult> Change(int sourceId, int id, string identity, string operation,
        string? code, bool terms, CancellationToken ct)
    {
        TempData["Notice"] = await matcher.Change(id, identity, operation, code, terms, User.Identity!.Name!, ct);
        return RedirectToAction(nameof(Mapping), new { sourceId });
    }
}
