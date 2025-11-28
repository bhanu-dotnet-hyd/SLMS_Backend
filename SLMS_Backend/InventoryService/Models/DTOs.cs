namespace InventoryService.Models
{
    public class RegisterDto
    {
        public string UserName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
    }

    public class LoginDto
    {
        public string UserName { get; set; }
        public string Password { get; set; }
    }

    public class RoleAssignDto
    {
        public string UserName { get; set; }
        public string Role { get; set; }
    }

}
