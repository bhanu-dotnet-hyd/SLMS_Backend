using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using System.IdentityModel.Tokens.Jwt;

namespace InventoryService.Security;

public class RoleClaimsTransformation : IClaimsTransformation
{
    private readonly UserManager<IdentityUser> _userManager;

    public RoleClaimsTransformation(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal == null) return principal;
        if (!principal.Identity?.IsAuthenticated ?? true) return principal;

        // If role claims already present, nothing to do
        if (principal.Claims.Any(c => c.Type == ClaimTypes.Role || c.Type == "role"))
            return principal;

        // Determine username from Name or sub
        var name = principal.FindFirst(ClaimTypes.Name)?.Value
                   ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrEmpty(name)) return principal;

        var user = await _userManager.FindByNameAsync(name);
        if (user == null) return principal;

        var roles = await _userManager.GetRolesAsync(user);
        if (roles == null || roles.Count == 0) return principal;

        var identity = new ClaimsIdentity();
        foreach (var r in roles)
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, r));
            identity.AddClaim(new Claim("role", r));
        }

        principal.AddIdentity(identity);
        return principal;
    }
}
