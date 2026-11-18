using System.ComponentModel.DataAnnotations;

namespace SRMS.Web.Models
{
    public class UsbDevicePolicy
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Hardware ID (VID/PID)")]
        public string DeviceHardwareId { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Device Description")]
        public string DeviceDescription { get; set; } = string.Empty;

        [Display(Name = "Assigned Machine (* for All)")]
        public string AssignedMachineName { get; set; } = "*";

        [Display(Name = "Access Permitted")]
        public bool IsAllowed { get; set; }

        public string CreatedBy { get; set; } = "System";
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
