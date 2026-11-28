using Microsoft.AspNetCore.Identity;

namespace VetClinic.Models
{
    public class User : IdentityUser
    {
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
    }
}
