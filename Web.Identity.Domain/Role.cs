using Microsoft.AspNetCore.Identity;

namespace Web.Identity.Domain;

public class Role : IdentityRole<int>
{
    public IEnumerable<UserRole> UserRoles { get; set; }
}