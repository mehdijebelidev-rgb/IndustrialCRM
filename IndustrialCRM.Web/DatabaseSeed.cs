using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Domain.Entities.User;
using IndustrialCRM.Infrastructure.Persistence;
using IndustrialCRM.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Web;

internal static class DatabaseSeed
{
    internal static async Task RunAsync(IServiceProvider services, IConfiguration config, IWebHostEnvironment environment)
    {
        var db = services.GetRequiredService<CrmDbContext>();
        var users = services.GetRequiredService<UserManager<User>>();
        var roles = services.GetRequiredService<RoleManager<Role>>();
        var adminName = config["Seed:AdminUsername"];
        var adminPassword = config["Seed:AdminPassword"];
        var demoPassword = config["Seed:DemoPassword"];
        var demo = environment.IsDevelopment() && config.GetValue<bool>("Seed:Demo");
        if (string.IsNullOrWhiteSpace(adminName) != string.IsNullOrWhiteSpace(adminPassword))
            throw new InvalidOperationException("Set both Seed:AdminUsername and Seed:AdminPassword.");

        if (!demo && string.IsNullOrWhiteSpace(adminName))
            return;

        await using var transaction = await db.Database.BeginTransactionAsync();

        if (!string.IsNullOrWhiteSpace(adminName))
            await CreateAccount(adminName.Trim(), adminPassword!, AppRoles.Administrator, "مدیر", "");

        if (demo)
        {
            await SeedCatalog(db);
            if (!string.IsNullOrWhiteSpace(demoPassword))
            {
                await CreateAccount("demo-customer", demoPassword, IndustrialCRM.Application.Services.AccountDirectory.CustomerRole, "مشتری", "آزمایشی");
                await CreateAccount("demo-company", demoPassword, IndustrialCRM.Application.Services.AccountDirectory.CustomerRole, "شرکت", "آزمایشی");
            }
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        async Task CreateAccount(string name, string password, string role, string first, string last)
        {
            if (await users.FindByNameAsync(name) is not null)
                return;

            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new Role { Name = role, DisplayName = role, IsSystem = true }));

            var user = new User { UserName = name, FirstName = first, LastName = last };
            Check(await users.CreateAsync(user, password));
            Check(await users.AddToRoleAsync(user, role));
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Code)));
    }

    private static async Task SeedCatalog(CrmDbContext db)
    {
        (string Slug, string Title)[] roots =
        [
            ("drill-bits", "سرمته و مته حفاری"),
            ("drill-rods", "میله و لوله حفاری"),
            ("compressor-parts", "قطعات کمپرسور"),
            ("loader-excavator-parts", "قطعات لودر و بیل"),
            ("hammers-hand-tools", "چکش و ابزار دستی"),
            ("hoses-fittings", "شلینگ و اتصالات"),
            ("safety-gear", "لوازم ایمنی"),
            ("oils-consumables", "روغن و مصرفی‌ها"),
        ];
        (string Slug, string Title)[] children =
        [
            ("button-bit", "سرمته دکمه‌ای"),
            ("cross-bit", "سرمته صلیبی"),
            ("diamond-bit", "مته الماسه"),
        ];
        (string Code, string Title, string Category)[] products =
        [
            ("DB-45-R32", "سرمته دکمه‌ای ۴۵ میلی‌متر رزوه R32", "button-bit"),
            ("DB-51-R32", "سرمته دکمه‌ای ۵۱ میلی‌متر رزوه R32", "button-bit"),
            ("DB-64-T38", "سرمته دکمه‌ای ۶۴ میلی‌متر رزوه T38", "button-bit"),
            ("CB-38-H22", "سرمته صلیبی ۳۸ میلی‌متر", "cross-bit"),
            ("CB-41-H22", "سرمته صلیبی ۴۱ میلی‌متر", "cross-bit"),
            ("TB-36-H22", "سرمته تیغه‌ای ۳۶ میلی‌متر", "cross-bit"),
            ("DB-76-T45", "سرمته دکمه‌ای ۷۶ میلی‌متر رزوه T45", "button-bit"),
            ("DM-30-NQ", "مته الماسه ۳۰ میلی‌متر", "diamond-bit"),
            ("ROD-R32", "میله حفاری R32", "drill-rods"),
            ("SAFE-H01", "کلاه ایمنی", "safety-gear"),
            ("CP-7310", "فیلتر کمپرسور 7310", "compressor-parts"),
            ("LD-L120", "فیلتر لودر L120", "loader-excavator-parts"),
        ];

        var categories = await db.Categories.ToDictionaryAsync(category => category.Slug);
        for (var index = 0; index < roots.Length; index++)
            AddCategory(roots[index], index, null);
        for (var index = 0; index < children.Length; index++)
            AddCategory(children[index], index, categories["drill-bits"]);

        var existing = (await db.Products.Select(product => product.Code).ToListAsync()).ToHashSet();
        foreach (var product in products.Where(product => !existing.Contains(product.Code)))
        {
            db.Products.Add(new Product
            {
                Code = product.Code,
                Title = product.Title,
                Category = categories[product.Category]
            });
        }

        void AddCategory((string Slug, string Title) sample, int order, Category? parent)
        {
            if (categories.ContainsKey(sample.Slug))
                return;
            var category = new Category { Title = sample.Title, Slug = sample.Slug, Parent = parent, SortOrder = order };
            categories.Add(sample.Slug, category);
            db.Categories.Add(category);
        }
    }
}
