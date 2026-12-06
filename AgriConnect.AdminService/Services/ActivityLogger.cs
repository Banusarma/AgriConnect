using AgriConnect.AdminService.Data;
using AgriConnect.AdminService.Models;

namespace AgriConnect.AdminService.Services
{
    public class ActivityLogger
    {
        private readonly AdminDbContext _context;

        public ActivityLogger(AdminDbContext context)
        {
            _context = context;
        }

        public async Task LogActivityAsync(
            int? userId,
            string userRole,
            string activityType,
            string description)
        {
            try
            {
                var activity = new SystemActivityLog
                {
                    UserId = userId,
                    UserRole = userRole,
                    ActivityType = activityType,
                    ActivityDescription = description,
                    ActivityDate = DateTime.UtcNow
                };

                _context.SystemActivityLogs.Add(activity);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Do not interrupt the main Admin operation.
                Console.WriteLine($"Activity logging error: {ex.Message}");
            }
        }
    }
}