using System.ComponentModel.DataAnnotations;

namespace SRMS.Web.Models
{
    public class ClientNode
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string MachineName { get; set; } = string.Empty;

        [MaxLength(45)]
        public string IpAddress { get; set; } = string.Empty;

        public string OperatingSystem { get; set; } = "Windows 11 Enterprise";
        public double CpuUsagePercent { get; set; }
        public double MemoryUsageMb { get; set; }
        public bool IsOnline { get; set; }
        public bool UsbIpTunnelActive { get; set; }
        public DateTime LastHeartbeat { get; set; } = DateTime.UtcNow;
    }
}
