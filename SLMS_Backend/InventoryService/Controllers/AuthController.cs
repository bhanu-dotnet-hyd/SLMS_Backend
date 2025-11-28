using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using InventoryService.Data;
using InventoryService.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace InventoryService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AuthController(IConfiguration config, UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _config = config;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest req)
        {
            var user = await _userManager.FindByNameAsync(req.Username);
            if (user == null) return Unauthorized();

            if (!await _userManager.CheckPasswordAsync(user, req.Password))
                return Unauthorized();

            var roles = await _userManager.GetRolesAsync(user);

            var token = await GenerateJwtToken(user.UserName, roles);
            return Ok(new { access_token = token, roles });
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequest req)
        {
            if (await _userManager.FindByNameAsync(req.Username) != null)
                return Conflict("User already exists");

            var user = new IdentityUser
            {
                UserName = req.Username,
                Email = req.Username
            };

            var result = await _userManager.CreateAsync(user, req.Password);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            var role = req.Role ?? "User";
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
            }
            await _userManager.AddToRoleAsync(user, role);

            return Ok(new { user.UserName, Role = role });
        }

        // New endpoint to inspect current authenticated user and roles
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var name = User.Identity?.Name ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "";
            var user = await _userManager.FindByNameAsync(name);
            if (user == null)
            {
                return Unauthorized();
            }

            var roles = await _userManager.GetRolesAsync(user);
            var claims = User.Claims.Select(c => new { c.Type, c.Value });
            return Ok(new { user = user.UserName, roles, claims });
        }

        //private async Task<string> GenerateJwtToken(string username, IEnumerable<string> roles)
        //{
        //    var key = _config["Jwt:Key"] ?? "fallback_dev_key_should_be_long_enough_1234567890";
        //    var keyBytes = Encoding.ASCII.GetBytes(key);
        //    if (keyBytes.Length < 32) // 256 bits
        //    {
        //        key = "fallback_dev_key_should_be_long_enough_1234567890";
        //        keyBytes = Encoding.ASCII.GetBytes(key);
        //    }

        //    var tokenHandler = new JwtSecurityTokenHandler();

        //    // Use standard 'sub' claim and emit name + one claim per role
        //    var claims = new List<Claim>
        //    {
        //        new Claim(JwtRegisteredClaimNames.Sub, username),
        //        new Claim(ClaimTypes.Name, username),
        //        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        //    };

        //    foreach (var r in roles)
        //    {
        //        // emit both claim types for compatibility
        //        claims.Add(new Claim("role", r));
        //        claims.Add(new Claim(ClaimTypes.Role, r));
        //    }

        //    var token = new JwtSecurityToken(
        //        claims: claims,
        //        expires: DateTime.UtcNow.AddHours(2),
        //        signingCredentials: new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256)
        //    );

        //    return tokenHandler.WriteToken(token);
        //}

        private async Task<string> GenerateJwtToken(string username, IEnumerable<string> roles)
        {
            var issuer = _config["JWT:Issuer"];
            var audience = _config["JWT:Audience"];
            var key = _config["JWT:Key"];

            var keyBytes = Encoding.UTF8.GetBytes(key);
            var signingKey = new SymmetricSecurityKey(keyBytes);

            var claims = new List<Claim>
    {
        new Claim(JwtRegisteredClaimNames.Sub, username),
        new Claim(ClaimTypes.Name, username),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };

            foreach (var r in roles)
            {
                claims.Add(new Claim("role", r));
                claims.Add(new Claim(ClaimTypes.Role, r));
            }

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(
                    int.Parse(_config["JWT:DurationInMinutes"] ?? "60")
                ),
                signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }


        public record LoginRequest(string Username, string Password);
        public record RegisterRequest(string Username, string Password, string Role);
    }
}
    