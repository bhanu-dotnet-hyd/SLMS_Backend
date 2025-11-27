using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authorization;
using InventoryService.Data;
using InventoryService.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.IdentityModel.Tokens;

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
            var role = roles.FirstOrDefault() ?? "User";

            var token = GenerateJwtToken(user.UserName, role);
            return Ok(new { access_token = token });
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

        private string GenerateJwtToken(string username, string role)
        {
            var key = _config["Jwt:Key"] ?? "fallback_dev_key_should_be_long_enough_1234567890";
            var keyBytes = Encoding.ASCII.GetBytes(key);
            if (keyBytes.Length < 32) // 256 bits
            {
                key = "fallback_dev_key_should_be_long_enough_1234567890";
                keyBytes = Encoding.ASCII.GetBytes(key);
            }

            var tokenHandler = new JwtSecurityTokenHandler();

            // Use standard 'sub' claim and a simple 'role' claim to ensure compatibility
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, username),
                new Claim("role", role)
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(2),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public record LoginRequest(string Username, string Password);
        public record RegisterRequest(string Username, string Password, string Role);
    }
}
