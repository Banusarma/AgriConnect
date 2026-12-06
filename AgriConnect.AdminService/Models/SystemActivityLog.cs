namespace AgriConnect.AdminService.Models
{
    public class SystemActivityLog
    {
        public int LogId { get; set; }

        public int? UserId { get; set; }

        public string? UserRole { get; set; }

        public string ActivityType { get; set; } = string.Empty;

        public string? ActivityDescription { get; set; }

        public DateTime? ActivityDate { get; set; }
    }
}
