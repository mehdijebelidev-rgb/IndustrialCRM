using IndustrialCRM.Domain.Entities;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace IndustrialCRM.Web.Models;

public sealed record AdminProducts(string Tab, List<Product> Items, int ProductCount, int TradingCount);

public sealed class NewProduct
{
    [Required(ErrorMessage = "نام کالا را وارد کنید."), StringLength(200)]
    public string Title { get; set; } = "";
    [Required(ErrorMessage = "کد کالا را وارد کنید."), StringLength(64)]
    public string Code { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "نوع کالا را انتخاب کنید.")]
    public int CategoryId { get; set; }
    [Required(ErrorMessage = "واحد را وارد کنید."), StringLength(40)]
    public string Unit { get; set; } = "عدد";
    [StringLength(120)] public string? Brand { get; set; }
    [StringLength(40)] public string? Amount { get; set; }
    [StringLength(80)] public string? Size { get; set; }
    [StringLength(80)] public string? Grade { get; set; }
    [StringLength(80)] public string? Kind { get; set; }
    public IFormFile? Photo { get; set; }
    [StringLength(4000)] public string? Description { get; set; }
    public bool IsActive { get; set; }
    [BindNever, ValidateNever] public List<Category> Categories { get; set; } = [];
}
