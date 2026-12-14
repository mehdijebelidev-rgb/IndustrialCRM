using System;
using System.Collections.Generic;
using System.Text;

namespace IndustrialCRM.Domain.Entities.User
{
    public class UserAddress
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Title { get; set; } = "";        
        public string Province { get; set; } = "";
        public string City { get; set; } = "";
        public string AddressLine { get; set; } = "";
        public string? PostalCode { get; set; }
        public string? ReceiverName { get; set; }
        public string? ReceiverPhone { get; set; }
        public bool IsDefault { get; set; }

        public User User { get; set; } = null!;
    }

}
