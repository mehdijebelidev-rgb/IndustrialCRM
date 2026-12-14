using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace IndustrialCRM.Domain.Entities.User
{
    public class UserRole : IdentityUserRole<int>
    {
        public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
        public User User { get; set; } = null!;
        public Role Role { get; set; } = null!;
    }

}
