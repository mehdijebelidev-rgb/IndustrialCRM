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
        (string Code, string Title, string Category, string EnglishTitle, string Use, string Specs)[] products =
        [
            ("DB-45-R32", "سرمته دکمه‌ای ۴۵ میلی‌متر رزوه R32", "button-bit", "45 mm button drill bit, R32 thread", "برای حفاری ضربه‌ای سنگ در سوراخ‌های کوچک", "قطر=۴۵ میلی‌متر|رزوه=R32|نوع نوک=دکمه‌ای"),
            ("DB-51-R32", "سرمته دکمه‌ای ۵۱ میلی‌متر رزوه R32", "button-bit", "51 mm button drill bit, R32 thread", "برای حفاری ضربه‌ای سنگ با بدنهٔ رزوه‌دار", "قطر=۵۱ میلی‌متر|رزوه=R32|نوع نوک=دکمه‌ای"),
            ("DB-64-T38", "سرمته دکمه‌ای ۶۴ میلی‌متر رزوه T38", "button-bit", "64 mm button drill bit, T38 thread", "برای حفاری ضربه‌ای در عملیات معدنی", "قطر=۶۴ میلی‌متر|رزوه=T38|نوع نوک=دکمه‌ای"),
            ("CB-38-H22", "سرمته صلیبی ۳۸ میلی‌متر", "cross-bit", "38 mm cross drill bit", "برای حفاری سنگ با سر برش صلیبی", "قطر=۳۸ میلی‌متر|اتصال نمونه=H22|نوع نوک=صلیبی"),
            ("CB-41-H22", "سرمته صلیبی ۴۱ میلی‌متر", "cross-bit", "41 mm cross drill bit", "برای حفاری سنگ با سر برش چهارلبه", "قطر=۴۱ میلی‌متر|اتصال نمونه=H22|نوع نوک=صلیبی"),
            ("TB-36-H22", "سرمته تیغه‌ای ۳۶ میلی‌متر", "cross-bit", "36 mm blade drill bit", "برای حفاری ضربه‌ای با لبهٔ تیغه‌ای", "قطر=۳۶ میلی‌متر|اتصال نمونه=H22|نوع نوک=تیغه‌ای"),
            ("DB-76-T45", "سرمته دکمه‌ای ۷۶ میلی‌متر رزوه T45", "button-bit", "76 mm button drill bit, T45 thread", "برای حفاری ضربه‌ای سنگ با قطر بزرگ‌تر", "قطر=۷۶ میلی‌متر|رزوه=T45|نوع نوک=دکمه‌ای"),
            ("DM-30-NQ", "مته الماسه ۳۰ میلی‌متر", "diamond-bit", "30 mm diamond drill bit", "برای نمایش نمونه‌گیری مغزه از سنگ", "قطر=۳۰ میلی‌متر|ساختار=حلقوی|نوع قسمت برش=الماسه"),
            ("ROD-R32", "میله حفاری R32", "drill-rods", "R32 drill rod", "برای انتقال ضربه و گردش از دستگاه به سرمته", "رزوه=R32|طول نمونه=۱٫۸ متر|جنس نمونه=فولاد آلیاژی"),
            ("SAFE-H01", "کلاه ایمنی", "safety-gear", "Safety hard hat", "برای نمایش تجهیزات حفاظت سر در کاتالوگ", "رنگ=زرد|جنس نمونه=پلی‌اتیلن|تنظیم اندازه=پیچی"),
            ("CP-7310", "فیلتر کمپرسور 7310", "compressor-parts", "7310 compressor filter", "برای نمایش فیلتر ورودی هوای کمپرسور", "کد=7310|ساختار=کارتریج استوانه‌ای|رسانه نمونه=کاغذ چین‌دار"),
            ("LD-L120", "فیلتر لودر L120", "loader-excavator-parts", "L120 loader filter", "برای نمایش فیلتر پیچی در دستهٔ قطعات لودر", "کد= L120|ساختار=پیچی|کاربرد نمونه=فیلتراسیون روغن"),
            ("HT-1500", "چکش زمین‌شناسی", "hammers-hand-tools", "Rock pick hammer", "برای نمونه‌برداری دستی از سنگ", "وزن نمونه=۱٫۵ کیلوگرم|سری=فولادی|دسته=روکش‌دار"),
            ("HF-12", "شلنگ هیدرولیک با اتصال پیچی", "hoses-fittings", "Hydraulic hose assembly", "برای نمایش اتصال انعطاف‌پذیر خطوط هیدرولیک", "قطر داخلی نمونه=۱۲ میلی‌متر|اتصال=پیچی|جنس نمونه=لاستیک تقویت‌شده"),
            ("HYD-46", "روغن هیدرولیک گرید ۴۶", "oils-consumables", "Grade 46 hydraulic oil", "برای نمایش یک کالای مصرفی در کاتالوگ هیدرولیک", "گرید نمونه=ISO VG 46|حجم نمونه=۵ لیتر|بسته‌بندی=گالن"),
        ];

        const string english = CustomerCulture.English;
        var categories = await db.Categories.Include(category => category.Translations)
            .ToDictionaryAsync(category => category.Slug);
        for (var index = 0; index < roots.Length; index++)
            AddCategory(roots[index], index, null);
        for (var index = 0; index < children.Length; index++)
            AddCategory(children[index], index, categories["drill-bits"]);

        var sampleCodes = products.Select(sample => sample.Code).ToArray();
        var existing = await db.Products.Include(product => product.Translations).Include(product => product.Attributes)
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

            if (product.Title == sample.Title)
            {
                if (string.IsNullOrWhiteSpace(product.ImageUrl))
                    product.ImageUrl = $"/images/demo/{sample.Code.ToLowerInvariant()}.jpg";
                if (string.IsNullOrWhiteSpace(product.Description))
                    product.Description = $"نمونهٔ آزمایشی {sample.Use}. تصویر و مشخصات برای نمایش کاتالوگ هستند.";

                if (product.Attributes.Count == 0)
                {
                    var sortOrder = 0;
                    foreach (var spec in sample.Specs.Split('|'))
                    {
                        var parts = spec.Split('=', 2, StringSplitOptions.TrimEntries);
                        product.Attributes.Add(new ProductAttribute
                        {
                            Name = parts[0],
                            Value = parts[1],
                            SortOrder = sortOrder++
                        });
                    }
                }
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

            if (category.Title == sample.Title && string.IsNullOrWhiteSpace(category.ImageUrl))
                category.ImageUrl = $"/images/demo/{sample.Slug}.jpg";

            if (category.Title == sample.Title && string.IsNullOrWhiteSpace(category.TitleEn) &&
                !category.Translations.Any(row => row.Language == english))
            {
                category.Translations.Add(new CategoryTranslation { Language = english, Title = sample.EnglishTitle });
            }
        }
    }
}
