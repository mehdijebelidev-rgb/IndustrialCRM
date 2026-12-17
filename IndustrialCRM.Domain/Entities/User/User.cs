using Microsoft.AspNetCore.Identity;

namespace IndustrialCRM.Domain.Entities.User
{
    public class User : IdentityUser<int>
    {
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string FullName => $"{FirstName} {LastName}".Trim();

        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? ModifiedAtUtc { get; set; }
        public DateTime? LastLoginAtUtc { get; set; }

        public int? CustomerId { get; set; }
        public Customer? Customer { get; set; }
        public ICollection<UserRole> UserRoles { get; set; } = [];
    }
}
