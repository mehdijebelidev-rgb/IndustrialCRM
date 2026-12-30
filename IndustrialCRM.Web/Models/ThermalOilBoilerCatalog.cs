using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Web.Localization;

namespace IndustrialCRM.Web.Models;

public static class ThermalOilBoilerCatalog
{
    public const string Code = "SA-OH";
    public const string Slug = "thermal-oil-boilers";

    public sealed record Variant(int Size, decimal Kw, int Btu, int Length, int Width, int Height,
        int FuelOil, int Gas)
    {
        public string Model => $"{Code}-{Size}";
        public int Kcal => Size * 1000;
    }

    // The catalog prints kW to three decimal places. BTU/h is transcribed independently.
    public static IReadOnlyList<Variant> Models { get; } =
    [
        new(500, 581, 1965000, 2000, 1700, 2100, 75, 71),
        new(750, 871.5m, 2947500, 2500, 1700, 2100, 102, 97),
        new(1000, 1162, 3930000, 3000, 2000, 2450, 150, 143),
        new(1250, 1452.5m, 4912500, 3300, 2000, 3450, 188, 179),
        new(1500, 1743, 5895000, 3300, 2150, 2650, 202, 193),
        new(2000, 2324, 7860000, 4100, 2150, 2650, 255, 243),
        new(2500, 2905, 9825000, 4500, 2400, 2950, 375, 385),
        new(3000, 3486, 11790000, 4500, 2750, 3100, 405, 386),
        new(4000, 4648, 15720000, 5600, 2750, 3100, 550, 525),
        new(5000, 5810, 19650000, 6000, 3000, 3250, 700, 668),
        new(6000, 6972, 23580000, 6000, 3300, 3250, 800, 763)
    ];

    public static Product Create(Category category)
    {
        const string english = "Super Action Thermal Oil Heater";
        var product = new Product
        {
            Code = Code, Category = category, Brand = "سوپر اکشن", Unit = "دستگاه",
            Title = "دیگ روغن داغ سوپر اکشن", TitleEn = english,
            ImageUrl = "/images/sa-oh-heater.png", IsActive = true,
            Description = """
                دیگ روغن داغ سوپر اکشن برای فرایندهای صنعتی طراحی شده است که به دمای بالا در فشار کاری پایین نیاز دارند. در این دستگاه، روغن حرارتی در کویل‌ها گردش می‌کند و گرما را به محل مصرف می‌رساند. سری SA-OH شامل ۱۱ مدل با ظرفیت ۵۰۰ هزار تا ۶ میلیون کیلوکالری در ساعت است.

                سوپر اکشن این دیگ‌ها را به‌صورت عمودی یا افقی می‌سازد. بسته به ظرفیت دستگاه، یک تا سه کویل در آن به کار می‌رود و هر کویل دو یا سه مسیر عبور دارد. طبق کاتالوگ سازنده، اتصالات جوشی با روش‌های غیرمخرب آزمایش می‌شوند و واحد کنترل کیفیت دستگاه را پیش از تحویل بررسی می‌کند.

                تجهیزات دستگاه شامل پوسته، کویل حرارتی، درهای جلو و عقب، عایق و پوشش، مشعل، ابزارهای اندازه‌گیری دما و فشار، شیرآلات، تابلو برق و شاسی است. ترکیب نهایی تجهیزات طبق سفارش مشتری تعیین می‌شود.
                """,
            Translations =
            [
                new ProductTranslation
                {
                    Language = CustomerCulture.English, Title = english, Unit = "unit",
                    Description = """
                        Super Action thermal oil heaters supply heat to industrial processes that require high temperatures at low operating pressure. Thermal oil circulates through the coils to carry heat to the process. The SA-OH series comprises 11 models rated from 500,000 to 6,000,000 kcal/h.

                        The heaters are available in vertical and horizontal configurations. Depending on capacity, each unit has one to three coils with two or three passes per coil. According to the manufacturer, welds undergo nondestructive testing and the quality control team inspects each heater before delivery.

                        Equipment includes the shell, heating coils, front and rear covers, insulation and cladding, burner, temperature and pressure instruments, valves, electrical panel and support frame. The final equipment package depends on the customer’s order.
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
        Spec("ظرفیت حرارتی", "۵۰۰٬۰۰۰ تا ۶٬۰۰۰٬۰۰۰ کیلوکالری در ساعت", "Heat output", "500,000–6,000,000 kcal/h");
        Spec("آرایش", "عمودی یا افقی", "Orientation", "Vertical or horizontal");
        Spec("تعداد کویل", "۱ تا ۳", "Coils", "1 to 3");
        Spec("تعداد پاس هر کویل", "۲ یا ۳", "Passes per coil", "2 or 3");
        Spec("جنس لوله", "ST 35.8 / ST 45.8", "Tube material", "ST 35.8 / ST 45.8");
        Spec("استانداردهای ذکرشده در کاتالوگ", "API 560 / API 530", "Standards cited in the catalog", "API 560 / API 530");
        Spec("آزمایش جوش", "آزمون غیرمخرب (NDT)", "Weld inspection", "Nondestructive testing (NDT)");
        Spec("راندمان برآوردی سازنده", "بیش از ۸۰ درصد", "Manufacturer’s estimated efficiency", "Above 80%");
        return product;
    }
}
