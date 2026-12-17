using IndustrialCRM.Domain.Entities.Base;
using IndustrialCRM.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace IndustrialCRM.Domain.Entities
{
    public class Product : BaseEntity
    {
        public ICollection<ProductTranslation> Translations { get; set; } = [];
        /// <summary>کد کالا (یکتا) مثل DB-45-R32</summary>
        public string Code { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
        public string? TitleEn { get; set; }
        public string? Slug { get; set; }

        public string? Brand { get; set; }
        public string? Description { get; set; }

        /// <summary>واحد: عدد، شاخه، کیلوگرم، تن ...</summary>
        public string Unit { get; set; } = "عدد";

        /// <summary>قیمت واحد (null = تماس بگیرید)</summary>
        public decimal? Price { get; set; }
        public DateTime? PriceUpdatedAt { get; set; }

        public StockStatus StockStatus { get; set; } = StockStatus.Inquiry;

        public string? ImageUrl { get; set; }
        public bool IsActive { get; set; } = true;

        // SEO
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }

        /// <summary>متن نرمال‌شده برای جست‌وجوی سریع (کد، عنوان فارسی/انگلیسی، برند، مشخصات)</summary>
        public string SearchText { get; private set; } = string.Empty;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public ICollection<ProductAttribute> Attributes { get; set; } = new List<ProductAttribute>();
        public ICollection<ProductPriceHistory> PriceHistory { get; set; } = new List<ProductPriceHistory>();
    }
}
