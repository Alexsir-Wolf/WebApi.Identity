using Microsoft.AspNetCore.Identity;

namespace Web.Identity.Domain;

public class User : IdentityUser<int>
{
    public string FullName { get; set; }
    public string Member { get; set; }
    public string OrgId { get; set; }

    public IEnumerable<UserRole> UserRoles { get; set; }
}