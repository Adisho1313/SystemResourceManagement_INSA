using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SRMS.Web.Models;

namespace SRMS.Web.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<ClientNode> ClientNodes => Set<ClientNode>();
        public DbSet<UsbDevicePolicy> UsbDevicePolicies => Set<UsbDevicePolicy>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    }
}
