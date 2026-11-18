using Microsoft.AspNetCore.Identity;
using SRMS.Web.Models;

namespace SRMS.Web.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureCreatedAsync();

            string[] roles = { "Admin", "SecurityAuditor", "Operator" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Seed default Admin account
            string adminEmail = "admin@insa.gov.et";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(admin, "Insa@2026!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, "Admin");
                }
            }

            // Seed sample USB/IP policies if empty
            if (!context.UsbDevicePolicies.Any())
            {
                context.UsbDevicePolicies.AddRange(
                    new UsbDevicePolicy
                    {
                        DeviceHardwareId = "VID_0781&PID_5567",
                        DeviceDescription = "SanDisk Cruzer Blade (Approved Encrypted Key)",
                        AssignedMachineName = "*",
                        IsAllowed = true,
                        CreatedBy = adminEmail
                    },
                    new UsbDevicePolicy
                    {
                        DeviceHardwareId = "VID_0951&PID_1666",
                        DeviceDescription = "Kingston DataTraveler (Unencrypted External)",
                        AssignedMachineName = "*",
                        IsAllowed = false,
                        CreatedBy = adminEmail
                    }
                );

                context.AuditLogs.Add(new AuditLog
                {
                    SourceMachine = "SRMS-CORE-SERVER",
                    EventType = "SYSTEM_INIT",
                    Details = "System Resource Management & USB/IP Policy Engine initialized.",
                    Severity = "Info"
                });

                await context.SaveChangesAsync();
            }
        }
    }
}
