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

        await using var transaction = await db.Database.BeginTransactionAsync();

        await EnsureProductTypes(db);
        await SteelCatalog.EnsureAsync(db);
        if (config.GetValue("Seed:ThermalOilBoiler", true) &&
            !await db.Products.IgnoreQueryFilters().AnyAsync(p => p.Code == ThermalOilBoilerCatalog.Code))
        {
            var category = db.Categories.Local.Single(c => c.Slug == ThermalOilBoilerCatalog.Slug);
            if (!category.IsDeleted)
                db.Products.Add(ThermalOilBoilerCatalog.Create(category));
        }
        if ((demo || config.GetValue<bool>("Seed:SteamBoiler")) &&
            !await db.Products.AnyAsync(p => p.Code == SteamBoilerCatalog.Code))
        {
            var category = db.Categories.Local.Single(c => c.Slug == SteamBoilerCatalog.Slug);
            db.Products.Add(SteamBoilerCatalog.Create(category));
        }
        if ((demo || config.GetValue<bool>("Seed:WarmWaterBoiler")) &&
            !await db.Products.AnyAsync(p => p.Code == WarmWaterBoilerCatalog.Code))
        {
            var category = db.Categories.Local.Single(c => c.Slug == WarmWaterBoilerCatalog.Slug);
            db.Products.Add(WarmWaterBoilerCatalog.Create(category));
        }
        if (!string.IsNullOrWhiteSpace(adminName))
            await CreateAccount(adminName.Trim(), adminPassword!, AppRoles.Administrator, "مدیر", "");

        if (demo)
        {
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

    // The same type identifiers drive the public menus, admin forms and pricing.
    private static async Task EnsureProductTypes(CrmDbContext db)
    {
        var labels = new System.Resources.ResourceManager("IndustrialCRM.Web.Resources.Localization.CustomerText",
            typeof(CustomerText).Assembly);
        var english = System.Globalization.CultureInfo.GetCultureInfo(CustomerCulture.English);
        var types = await db.Categories.Include(c => c.Translations).ToDictionaryAsync(c => c.Slug);

        // Retire the two former catalog groups without deleting products or their history.
        foreach (var slug in new[] { "stone", "cement" })
            if (types.TryGetValue(slug, out var retired) && !retired.IsDeleted)
            {
                retired.IsActive = false;
                retired.IsDeleted = true;
                retired.UpdatedAt = DateTime.UtcNow;
            }

        void Ensure(CatalogMenuItem item, int order, Category? parent)
        {
            if (!types.TryGetValue(item.Slug, out var type))
            {
                type = new Category
                {
                    Slug = item.Slug, Parent = parent, SortOrder = order,
                    Title = labels.GetString(item.TitleKey, System.Globalization.CultureInfo.InvariantCulture)!
                };
                db.Categories.Add(type);
                types.Add(item.Slug, type);
            }
            if (!type.IsDeleted && string.IsNullOrWhiteSpace(type.TitleEn) &&
                !type.Translations.Any(t => t.Language == CustomerCulture.English))
                type.Translations.Add(new CategoryTranslation
                {
                    Language = CustomerCulture.English, Title = labels.GetString(item.TitleKey, english)!
                });
        }

        var order = 0;
        foreach (var item in CatalogMenu.Products.Concat(CatalogMenu.Trading))
            Ensure(item, order++, null);
        foreach (var item in CatalogMenu.SteelGroups)
            Ensure(item, order++, types[CatalogMenu.IronAndSteelSlug]);
    }
}
