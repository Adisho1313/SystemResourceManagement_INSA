using System.ComponentModel.DataAnnotations;

namespace SRMS.Web.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string SourceMachine { get; set; } = string.Empty;
        public string EventType { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string Severity { get; set; } = "Info";
    }
}
