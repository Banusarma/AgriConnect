namespace AgriConnect.AdminService.Models
{
    public class UserManagement
    {
        public int UserManagementId { get; set; }

        public int UserId { get; set; }

        public string UserRole { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public DateTime? RegistrationDate { get; set; }

        public string? AccountStatus { get; set; }
    }
}
