using IndustrialCRM.Domain.Entities.Base;
using System;
using System.Collections.Generic;
using System.Text;

namespace IndustrialCRM.Domain.Entities
{
    public class Category : BaseEntity
    {
        public ICollection<CategoryTranslation> Translations { get; set; } = [];
        public string Title { get; set; } = string.Empty;
        public string? TitleEn { get; set; }

        /// <summary>اسلاگ یکتا برای URL (مثلاً drill-bits)</summary>
        public string Slug { get; set; } = string.Empty;

        public string? Description { get; set; }

        /// <summary>کلاس آیکون Bootstrap Icons، مثلاً bi-wrench-adjustable</summary>
        public string? IconClass { get; set; }
        public string? ImageUrl { get; set; }

        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;

        // SEO
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }

        public int? ParentId { get; set; }
        public Category? Parent { get; set; }
        public ICollection<Category> Children { get; set; } = new List<Category>();

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
