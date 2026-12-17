using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Web.Localization;
using IndustrialCRM.Domain.Entities.User;
using IndustrialCRM.Domain.Enums;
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
                await CreateAccount("demo-customer", demoPassword, IndustrialCRM.Application.Services.AccountDirectory.CustomerRole, "مشتری", "آزمایشی", CustomerType.Individual);
                await CreateAccount("demo-company", demoPassword, IndustrialCRM.Application.Services.AccountDirectory.CustomerRole, "شرکت", "آزمایشی", CustomerType.Company);
            }
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        async Task CreateAccount(string name, string password, string role, string first, string last, CustomerType? customerType = null)
        {
            if (await users.FindByNameAsync(name) is not null)
                return;

            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new Role { Name = role, DisplayName = role, IsSystem = true }));

            var user = new User { UserName = name, FirstName = first, LastName = last };
            if (customerType is { } type)
            {
                user.Customer = new Customer
                {
                    Type = type,
                    FirstName = first,
                    LastName = last,
                    CreatedAt = user.CreatedAtUtc
                };
            }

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
        (string Slug, string Title, string EnglishTitle)[] roots =
        [
            ("drill-bits", "سرمته و مته حفاری", "Drill bits"),
            ("drill-rods", "میله و لوله حفاری", "Drill rods and pipes"),
            ("compressor-parts", "قطعات کمپرسور", "Compressor parts"),
            ("loader-excavator-parts", "قطعات لودر و بیل", "Loader and excavator parts"),
            ("hammers-hand-tools", "چکش و ابزار دستی", "Hammers and hand tools"),
            ("hoses-fittings", "شلینگ و اتصالات", "Hoses and fittings"),
            ("safety-gear", "لوازم ایمنی", "Safety equipment"),
            ("oils-consumables", "روغن و مصرفی‌ها", "Oils and consumables"),
        ];
        (string Slug, string Title, string EnglishTitle)[] children =
        [
            ("button-bit", "سرمته دکمه‌ای", "Button drill bits"),
            ("cross-bit", "سرمته صلیبی", "Cross drill bits"),
            ("diamond-bit", "مته الماسه", "Diamond drill bits"),
        ];
        (string Code, string Title, string Category, string EnglishTitle)[] products =
        [
            ("DB-45-R32", "سرمته دکمه‌ای ۴۵ میلی‌متر رزوه R32", "button-bit", "45 mm button drill bit, R32 thread"),
            ("DB-51-R32", "سرمته دکمه‌ای ۵۱ میلی‌متر رزوه R32", "button-bit", "51 mm button drill bit, R32 thread"),
            ("DB-64-T38", "سرمته دکمه‌ای ۶۴ میلی‌متر رزوه T38", "button-bit", "64 mm button drill bit, T38 thread"),
            ("CB-38-H22", "سرمته صلیبی ۳۸ میلی‌متر", "cross-bit", "38 mm cross drill bit"),
            ("CB-41-H22", "سرمته صلیبی ۴۱ میلی‌متر", "cross-bit", "41 mm cross drill bit"),
            ("TB-36-H22", "سرمته تیغه‌ای ۳۶ میلی‌متر", "cross-bit", "36 mm blade drill bit"),
            ("DB-76-T45", "سرمته دکمه‌ای ۷۶ میلی‌متر رزوه T45", "button-bit", "76 mm button drill bit, T45 thread"),
            ("DM-30-NQ", "مته الماسه ۳۰ میلی‌متر", "diamond-bit", "30 mm diamond drill bit"),
            ("ROD-R32", "میله حفاری R32", "drill-rods", "R32 drill rod"),
            ("SAFE-H01", "کلاه ایمنی", "safety-gear", "Safety hard hat"),
            ("CP-7310", "فیلتر کمپرسور 7310", "compressor-parts", "7310 compressor filter"),
            ("LD-L120", "فیلتر لودر L120", "loader-excavator-parts", "L120 loader filter"),
        ];

        const string english = CustomerCulture.English;
        var categories = await db.Categories.Include(category => category.Translations)
            .ToDictionaryAsync(category => category.Slug);
        for (var index = 0; index < roots.Length; index++)
            AddCategory(roots[index], index, null);
        for (var index = 0; index < children.Length; index++)
            AddCategory(children[index], index, categories["drill-bits"]);

        var sampleCodes = products.Select(sample => sample.Code).ToArray();
        var existing = await db.Products.Include(product => product.Translations)
            .Where(product => sampleCodes.Contains(product.Code)).ToDictionaryAsync(product => product.Code);
        foreach (var sample in products)
        {
            if (!existing.TryGetValue(sample.Code, out var product))
            {
                product = new Product
                {
                    Code = sample.Code,
                    Title = sample.Title,
                    Category = categories[sample.Category]
                };
                db.Products.Add(product);
            }

            if (product.Title == sample.Title && string.IsNullOrWhiteSpace(product.TitleEn) &&
                !product.Translations.Any(row => row.Language == english))
            {
                product.Translations.Add(new ProductTranslation { Language = english, Title = sample.EnglishTitle });
            }
        }

        void AddCategory((string Slug, string Title, string EnglishTitle) sample, int order, Category? parent)
        {
            if (!categories.TryGetValue(sample.Slug, out var category))
            {
                category = new Category { Title = sample.Title, Slug = sample.Slug, Parent = parent, SortOrder = order };
                categories.Add(sample.Slug, category);
                db.Categories.Add(category);
            }

            if (category.Title == sample.Title && string.IsNullOrWhiteSpace(category.TitleEn) &&
                !category.Translations.Any(row => row.Language == english))
            {
                category.Translations.Add(new CategoryTranslation { Language = english, Title = sample.EnglishTitle });
            }
        }
    }
}
