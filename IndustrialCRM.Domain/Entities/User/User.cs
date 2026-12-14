using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace IndustrialCRM.Domain.Entities.User
{
    public class User : IdentityUser<int>
    {
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string FullName => $"{FirstName} {LastName}".Trim();

       /// <summary>
       /// اطلاعات فاکتور
       /// </summary>
        public string? NationalCode { get; set; }       // کد ملی (حقیقی)
        public string? CompanyName { get; set; }
        public string? CompanyNationalId { get; set; }  // شناسه ملی (حقوقی)
        public string? EconomicCode { get; set; }       // کد اقتصادی

        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; }             // حذف منطقی
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? ModifiedAtUtc { get; set; }
        public DateTime? LastLoginAtUtc { get; set; }
        /// <summary>
        /// نقش کاربر 
        /// </summary>
        public ICollection<UserRole> UserRoles { get; set; } = [];
        /// <summary>
        /// آدرس ها
        /// </summary>
        public ICollection<UserAddress> Addresses { get; set; } = [];
    }

}
