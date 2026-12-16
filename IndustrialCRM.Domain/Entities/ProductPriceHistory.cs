using IndustrialCRM.Domain.Entities.Base;
using System;
using System.Collections.Generic;
using System.Text;

namespace IndustrialCRM.Domain.Entities
{
    public class ProductPriceHistory : BaseEntity
    {
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;

        public decimal? OldPrice { get; set; }
        public decimal? NewPrice { get; set; }

        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
        public string? ChangedBy { get; set; }
    }
}
