using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NLog;
using SRMS.Web.Data;
using SRMS.Web.Models;

namespace SRMS.Web.Controllers
{
    [Authorize]
    public class PolicyController : Controller
    {
        private readonly ApplicationDbContext _context;
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public PolicyController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Mark nodes offline if no heartbeat in 30 seconds
            var threshold = DateTime.UtcNow.AddSeconds(-30);
            var staleNodes = await _context.ClientNodes
                .Where(n => n.IsOnline && n.LastHeartbeat < threshold)
                .ToListAsync();

            if (staleNodes.Any())
            {
                staleNodes.ForEach(n => n.IsOnline = false);
                await _context.SaveChangesAsync();
            }

            ViewBag.Nodes = await _context.ClientNodes.OrderByDescending(n => n.LastHeartbeat).ToListAsync();
            ViewBag.Logs = await _context.AuditLogs.OrderByDescending(l => l.Timestamp).Take(30).ToListAsync();
            var policies = await _context.UsbDevicePolicies.OrderByDescending(p => p.UpdatedAt).ToListAsync();
            return View(policies);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePolicy(UsbDevicePolicy policy)
        {
            if (ModelState.IsValid)
            {
                policy.CreatedBy = User.Identity?.Name ?? "Admin";
                policy.UpdatedAt = DateTime.UtcNow;
                _context.UsbDevicePolicies.Add(policy);

                _context.AuditLogs.Add(new AuditLog
                {
                    SourceMachine = "WEB-CONSOLE",
                    EventType = "POLICY_CREATED",
                    Details = $"Admin {policy.CreatedBy} set {policy.DeviceHardwareId} Allowed={policy.IsAllowed} for [{policy.AssignedMachineName}]",
                    Severity = "Info"
                });

                await _context.SaveChangesAsync();
                Logger.Info($"RBAC Admin {policy.CreatedBy} created USB/IP policy for {policy.DeviceHardwareId}.");
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePolicy(int id)
        {
            var policy = await _context.UsbDevicePolicies.FindAsync(id);
            if (policy != null)
            {
                policy.IsAllowed = !policy.IsAllowed;
                policy.UpdatedAt = DateTime.UtcNow;

                _context.AuditLogs.Add(new AuditLog
                {
                    SourceMachine = "WEB-CONSOLE",
                    EventType = "POLICY_UPDATED",
                    Details = $"Admin {User.Identity?.Name} toggled {policy.DeviceHardwareId} to Allowed={policy.IsAllowed}",
                    Severity = "Warning"
                });

                await _context.SaveChangesAsync();
                Logger.Info($"RBAC Admin {User.Identity?.Name} toggled USB policy {policy.DeviceHardwareId} -> {policy.IsAllowed}.");
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
