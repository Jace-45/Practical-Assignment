using Practical_Assignment.Data;
using Practical_Assignment.Models;

namespace Practical_Assignment.Services
{
    public class AuditLogService
    {
        private readonly ApplicationDbContext _context;

  public AuditLogService(ApplicationDbContext context)
        {
    _context = context;
        }

        public async Task LogAsync(int memberId, string action, string? details = null, string? ipAddress = null)
        {
       var log = new AuditLog
        {
       MemberId = memberId,
                Action = action,
     Details = details,
                IpAddress = ipAddress,
    Timestamp = DateTime.UtcNow
 };

     _context.AuditLogs.Add(log);
            await _context.SaveChangesAsync();
        }
    }
}
