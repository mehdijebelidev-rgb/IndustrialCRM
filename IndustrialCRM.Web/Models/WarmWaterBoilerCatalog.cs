using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Web.Localization;

namespace IndustrialCRM.Web.Models;

public static class WarmWaterBoilerCatalog
{
    public const string Code = "SA-WWB";
    public const string Slug = "hot-water-boilers";

    public sealed record Variant(int Size, int Kw, int Btu, int Length, int Diameter, int Height,
        int Passes, int Water, string? Valve)
    {
        public string Model => $"{Code}-{Size}";
        public int Kcal => Size * 1000;
    }

    // Transcribed from the catalog. Glare obscures the last safety valve sizes.
    public static IReadOnlyList<Variant> Models { get; } =
    [
        new(100, 116, 393000, 1320, 620, 970, 2, 2, "¾"),
        new(120, 139, 471600, 1320, 620, 970, 2, 2, "¾"),
        new(160, 186, 628800, 1876, 800, 1180, 2, 3, "¾"),
        new(200, 232, 786000, 1876, 800, 1180, 2, 3, "¾"),
        new(250, 291, 982500, 1900, 1050, 1445, 2, 3, "1"),
        new(300, 349, 1179000, 1900, 1050, 1445, 2, 3, "1"),
        new(350, 407, 1375500, 1900, 1050, 1550, 2, 4, "1"),
        new(400, 465, 1572000, 1950, 1115, 1606, 2, 4, "1"),
        new(500, 581, 1965000, 1950, 1115, 1606, 3, 4, "1"),
        new(600, 697, 2358000, 2200, 1115, 1606, 3, 4, "1"),
        new(700, 813, 2751000, 2240, 1215, 1665, 3, 4, null),
        new(800, 930, 3144000, 2240, 1215, 1665, 3, 4, null),
        new(900, 1046, 3537000, 2240, 1300, 1750, 3, 5, null),
        new(1000, 1162, 3930000, 2400, 1400, 1800, 3, 5, null)
    ];

    public static Product Create(Category category)
    {
        const string english = "Super Action Steel Warm Water Boiler";
        var product = new Product
        {
            Code = Code, Category = category, Brand = "سوپر اکشن", Unit = "دستگاه",
            Title = "دیگ آب گرم فولادی سوپر اکشن", TitleEn = english,
            ImageUrl = "/images/sa-wwb-red.png", IsActive = true,
            Description = """
                دیگ‌های آب گرم فولادی سوپر اکشن در سری SA-WWB شامل ۱۴ مدل با توان حرارتی ۱۱۶ تا ۱٬۱۶۲ کیلووات هستند. طبق جدول کاتالوگ، مدل‌های ۱۰۰ تا ۴۰۰ دوپاس و مدل‌های ۵۰۰ تا ۱۰۰۰ سه‌پاس هستند.

                سازنده برای ظرفیت‌های تا ۴۰۰٬۰۰۰ کیلوکالری در ساعت طرح شعله‌برگشتی و برای ظرفیت‌های بالاتر از ۳۰۰٬۰۰۰ کیلوکالری در ساعت امکان ساخت با محفظه پشت‌تر یا پشت‌خشک را معرفی کرده است.

                طبق کاتالوگ، طراحی با نرم‌افزارهای Super Action Boiler Design و Fire CAD بر مبنای استانداردهای ISIRI 7911 و BS 855 انجام می‌شود. مراحل ساخت و آزمایش تحت نظارت بازرسی فنی و واحد کنترل کیفیت انجام می‌گیرد.
                """,
            Translations =
            [
                new ProductTranslation
                {
                    Language = CustomerCulture.English, Title = english, Unit = "unit",
                    Description = """
                        The Super Action SA-WWB series includes 14 steel warm water boilers rated from 116 to 1,162 kW. Models 100 through 400 have two passes, while models 500 through 1000 have three.

                        The manufacturer describes a reverse-flame design up to 400,000 kcal/h and wet-back or dry-back configurations above 300,000 kcal/h.

                        According to the catalog, designs use Super Action Boiler Design and Fire CAD with reference to ISIRI 7911 and BS 855. Technical inspectors and the factory quality control team oversee production and testing.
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
        Spec("ظرفیت حرارتی", "۱۰۰٬۰۰۰ تا ۱٬۰۰۰٬۰۰۰ کیلوکالری در ساعت", "Heat output", "100,000–1,000,000 kcal/h");
        Spec("تعداد پاس", "۲ یا ۳", "Passes", "2 or 3");
        Spec("ورودی و خروجی آب", "۲ تا ۵ اینچ", "Water inlet and outlet", "2–5 in");
        Spec("ورق فولادی", "A516 Gr. 70 / 17Mn4", "Steel plate", "A516 Gr. 70 / 17Mn4");
        Spec("لوله بدون درز", "A106 Gr. B / ST 35.8", "Seamless tubes", "A106 Gr. B / ST 35.8");
        Spec("روش‌های جوشکاری", "SMAW، MIG، MAG و TIG", "Welding processes", "SMAW, MIG, MAG and TIG");
        Spec("استاندارد جوشکاری", "ASME Section IX", "Welding standard", "ASME Section IX");
        return product;
    }
}
