using IndustrialCRM.Domain.Entities.Base;
using System;
using System.Collections.Generic;
using System.Text;

namespace IndustrialCRM.Domain.Entities
{
    public class ProductAttribute : BaseEntity
    {
        public ICollection<ProductAttributeTranslation> Translations { get; set; } = [];
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;

        public string Name { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }
}
