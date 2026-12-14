using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace IndustrialCRM.Domain.Entities.User
{
    public class Role : IdentityRole<int>
    {
        public string DisplayName { get; set; } = "";   
        public string? Description { get; set; }
        public bool IsSystem { get; set; } = false;              //نقش سیستمی 
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public ICollection<UserRole> UserRoles { get; set; } = [];
    }
}
