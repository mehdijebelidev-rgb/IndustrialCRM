using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Web.Localization;

namespace IndustrialCRM.Web.Models;

public static class SteamBoilerCatalog
{
    public const string Code = "SA-SB";
    public const string Slug = "steam-boilers";

    public sealed record Variant(int Rate, int Pounds, int Kcal, int Kw, int Length, int Width,
        int Height, string Water, string Steam, string? Valve)
    {
        public string Model => $"{Code}-{Rate}";
    }

    // Values as printed in the supplied Super Action brochure. Glare obscures the last valve sizes.
    public static IReadOnlyList<Variant> Models { get; } =
    [
        new(500, 1100, 282000, 328, 2000, 1450, 2000, "1", "1½", "1"),
        new(1000, 2200, 554000, 644, 3120, 1730, 2280, "1", "1½", "1¼"),
        new(1500, 3300, 830000, 965, 3500, 1950, 2470, "1", "2", "1½"),
        new(2000, 4400, 1107000, 1287, 3767, 2000, 3210, "1", "2½", "1½"),
        new(2500, 5500, 1385000, 1609, 4078, 2200, 3290, "1", "2½", "1½"),
        new(3000, 6600, 1662000, 1931, 4250, 2260, 3390, "1", "3", "2"),
        new(3500, 7700, 1939000, 2253, 4418, 2360, 3460, "1¼", "3", "2"),
        new(4000, 8800, 2215000, 2574, 4700, 2440, 3660, "1¼", "4", null),
        new(5000, 11000, 2769000, 3218, 5000, 2570, 3810, "1½", "4", null),
        new(6000, 13200, 3323000, 3862, 5600, 2620, 3860, "1½", "4", null),
        new(7000, 15400, 3876000, 4505, 5650, 2770, 4000, "1½", "5", null),
        new(8000, 17800, 4431000, 5149, 5750, 3000, 4260, "1½", "5", null)
    ];

    public static Product Create(Category category)
    {
        var product = new Product
        {
            Code = Code, Category = category, Brand = "سوپر اکشن", Unit = "دستگاه",
            Title = "دیگ بخار صنعتی سوپر اکشن", TitleEn = "Super Action Industrial Steam Boiler",
            ImageUrl = "/images/sa-sb-steam-boiler.png", IsActive = true,
            Description = """
                دیگ‌های بخار سری SA-SB سوپر اکشن در دو آرایش افقی و عمودی و با محفظه برگشت شعله از نوع پشت‌تر یا پشت‌خشک تولید می‌شوند. ظرفیت تولید بخار در ۱۲ مدل جدول از ۵۰۰ تا ۸٬۰۰۰ کیلوگرم در ساعت است.

                طبق کاتالوگ سازنده، طراحی با نرم‌افزارهای Boiler Design Professional و Fire CAD بر مبنای استاندارد ISIRI 4231 و معادل بریتانیایی آن BS 2790 انجام می‌شود. در صورت نیاز، طرح با بخش هشتم استاندارد ASME نیز مقایسه می‌شود.

                در ساخت این سری از ورق فولادی مقاوم به حرارت و لوله‌های بدون درز استفاده می‌شود. روش‌های جوشکاری شامل SMAW، MIG، MAG و TIG است. کاتالوگ به تأیید دستورالعمل‌های جوشکاری و بازرسی فنی در مراحل ساخت و آزمایش اشاره دارد.
                """,
            Translations =
            [
                new ProductTranslation
                {
                    Language = CustomerCulture.English, Title = "Super Action Industrial Steam Boiler", Unit = "unit",
                    Description = """
                        Super Action manufactures the SA-SB series in horizontal and vertical configurations with wet-back or dry-back designs. The 12 models listed in the table deliver 500 to 8,000 kg of steam per hour.

                        According to the manufacturer's catalog, the boilers are designed using Boiler Design Professional and Fire CAD with reference to ISIRI 4231 and its British counterpart, BS 2790. Designs are also compared with ASME Section VIII when required.

                        The series uses heat-resistant steel plate and seamless tubes. Welding processes include SMAW, MIG, MAG and TIG. The catalog describes welding procedure qualification and technical inspections during fabrication and testing.
                        """
                }
            ]
        };
        void Spec(string name, string value, string enName, string enValue)
        {
            product.Attributes.Add(new ProductAttribute
            {
                Name = name, Value = value, SortOrder = product.Attributes.Count,
                Translations = [new ProductAttributeTranslation { Language = CustomerCulture.English, Name = enName, Value = enValue }]
            });
        }
        Spec("ظرفیت مدل‌های جدول", "۵۰۰ تا ۸٬۰۰۰ کیلوگرم در ساعت", "Listed steam output", "500–8,000 kg/h");
        Spec("فشار کاری سری", "۶ تا ۲۰ بار", "Series working pressure", "6–20 bar");
        Spec("آرایش", "افقی یا عمودی", "Orientation", "Horizontal or vertical");
        Spec("محفظه برگشت شعله", "پشت‌تر یا پشت‌خشک", "Configuration", "Wet-back or dry-back");
        Spec("ورق فولادی", "A516 Gr. 70 / 17Mn4", "Steel plate", "A516 Gr. 70 / 17Mn4");
        Spec("لوله بدون درز", "A106 Gr. B / ST 35.8", "Seamless tubes", "A106 Gr. B / ST 35.8");
        Spec("استاندارد جوشکاری", "ASME Section IX", "Welding standard", "ASME Section IX");
        return product;
    }
}
