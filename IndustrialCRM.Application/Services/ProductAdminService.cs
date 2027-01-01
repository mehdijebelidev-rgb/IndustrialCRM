using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Application.Services;

public sealed class ProductAdminService(CrmDbContext db)
{
    private IQueryable<Product> Catalog => db.Products.AsNoTracking()
        .Where(p => !p.IsDeleted && !p.Category.IsDeleted &&
            (p.Category.Parent == null || !p.Category.Parent.IsDeleted))
        .Include(p => p.Category).ThenInclude(c => c.Parent);

    public Task<List<Product>> List(CancellationToken ct) =>
        Catalog.OrderByDescending(p => p.Id).ToListAsync(ct);

    public Task<Product?> Details(int id, CancellationToken ct) =>
        Catalog.Include(p => p.Attributes.Where(a => !a.IsDeleted).OrderBy(a => a.SortOrder))
            .SingleOrDefaultAsync(p => p.Id == id, ct);

    private IQueryable<Category> Available => db.Categories.AsNoTracking()
        .Where(c => !c.IsDeleted && c.IsActive &&
            (c.Parent == null || (!c.Parent.IsDeleted && c.Parent.IsActive)));

    public Task<List<Category>> Categories(CancellationToken ct) =>
        Available.Include(c => c.Parent).OrderBy(c => c.SortOrder).ThenBy(c => c.Title).ToListAsync(ct);

    public async Task<string?> Create(Product product, string actor, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await Available.AnyAsync(c => c.Id == product.CategoryId, ct))
            return "نوع کالا انتخاب‌شده در دسترس نیست.";
        product.Code = product.Code.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Code.ToUpper() == product.Code, ct))
            return "این کد قبلاً ثبت شده است. برای کالاهای حذف‌شده نیز کد محفوظ می‌ماند.";
        if (product.Price.HasValue)
        {
            product.PriceUpdatedAt = DateTime.UtcNow;
            product.PriceHistory.Add(new ProductPriceHistory
            {
                ChangedBy = actor, NewPrice = product.Price, ChangedAt = product.PriceUpdatedAt.Value
            });
        }
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return null;
    }

    public async Task<bool> SetActive(int id, bool active, CancellationToken ct) =>
        await db.Products.Where(p => p.Id == id && !p.IsDeleted)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.IsActive, active)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow), ct) == 1;

    public async Task<bool> Delete(int id, CancellationToken ct) =>
        await db.Products.Where(p => p.Id == id && !p.IsDeleted)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.IsDeleted, true)
                .SetProperty(p => p.IsActive, false).SetProperty(p => p.UpdatedAt, DateTime.UtcNow), ct) == 1;
}
