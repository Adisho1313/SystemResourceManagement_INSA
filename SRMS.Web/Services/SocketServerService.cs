using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NLog;
using SRMS.Web.Data;
using SRMS.Web.Models;

namespace SRMS.Web.Services
{
    public class SocketServerService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public SocketServerService(IServiceScopeFactory scopeFactory, IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            int port = _configuration.GetValue<int>("SocketServer:Port", 9050);
            TcpListener listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            Logger.Info($"[SRMS Socket Engine] Listening for Desktop Agents & USB/IP channels on TCP port {port}.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    TcpClient client = await listener.AcceptTcpClientAsync(stoppingToken);
                    _ = Task.Run(() => HandleClientConnectionAsync(client, stoppingToken), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "TCP Listener encountered a connection exception.");
                }
            }

            listener.Stop();
        }

        private async Task HandleClientConnectionAsync(TcpClient client, CancellationToken token)
        {
            string remoteIp = ((IPEndPoint?)client.Client.RemoteEndPoint)?.Address.ToString() ?? "Unknown";

            try
            {
                using (client)
                await using (NetworkStream stream = client.GetStream())
                {
                    byte[] buffer = new byte[4096];
                    int bytesRead = await stream.ReadAsync(buffer, token);
                    if (bytesRead == 0) return;

                    string rawMessage = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    var telemetry = JsonSerializer.Deserialize<AgentTelemetryDto>(rawMessage);

                    if (telemetry == null || string.IsNullOrWhiteSpace(telemetry.MachineName))
                        return;

                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                    // 1. Upsert Desktop Node Resource Metrics
                    var node = await db.ClientNodes.FirstOrDefaultAsync(n => n.MachineName == telemetry.MachineName, token);
                    if (node == null)
                    {
                        node = new ClientNode { MachineName = telemetry.MachineName };
                        db.ClientNodes.Add(node);
                        Logger.Info($"New desktop endpoint registered: {telemetry.MachineName} ({remoteIp})");
                    }

                    node.IpAddress = remoteIp;
                    node.CpuUsagePercent = telemetry.CpuUsage;
                    node.MemoryUsageMb = telemetry.MemoryUsageMb;
                    node.UsbIpTunnelActive = telemetry.IsUsbIpChannelActive;
                    node.IsOnline = true;
                    node.LastHeartbeat = DateTime.UtcNow;

                    // 2. Evaluate USB / USB-IP Access Control Policy
                    string enforcementCommand = "ACK_OK";

                    if (!string.IsNullOrWhiteSpace(telemetry.DetectedUsbHardwareId))
                    {
                        var policy = await db.UsbDevicePolicies
                            .Where(p => p.DeviceHardwareId == telemetry.DetectedUsbHardwareId &&
                                       (p.AssignedMachineName == telemetry.MachineName || p.AssignedMachineName == "*"))
                            .OrderByDescending(p => p.AssignedMachineName == telemetry.MachineName)
                            .FirstOrDefaultAsync(token);

                        bool isAuthorized = policy != null && policy.IsAllowed;
                        enforcementCommand = isAuthorized ? "ALLOW_USBIP" : "BLOCK_USB";

                        var audit = new AuditLog
                        {
                            SourceMachine = telemetry.MachineName,
                            EventType = isAuthorized ? "USBIP_ACCESS_GRANTED" : "USBIP_ACCESS_BLOCKED",
                            Details = $"Hardware ID [{telemetry.DetectedUsbHardwareId}] over USB/IP tunnel -> Decision: {enforcementCommand}",
                            Severity = isAuthorized ? "Info" : "Warning"
                        };

                        db.AuditLogs.Add(audit);

                        if (isAuthorized)
                            Logger.Info($"[{audit.EventType}] {audit.SourceMachine}: {audit.Details}");
                        else
                            Logger.Warn($"[{audit.EventType}] {audit.SourceMachine}: {audit.Details}");
                    }

                    await db.SaveChangesAsync(token);

                    // 3. Dispatch Enforcement Command back over TCP Socket
                    byte[] responsePayload = Encoding.UTF8.GetBytes(enforcementCommand);
                    await stream.WriteAsync(responsePayload, token);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error processing socket stream from {remoteIp}");
            }
        }
    }

    public class AgentTelemetryDto
    {
        public string MachineName { get; set; } = string.Empty;
        public double CpuUsage { get; set; }
        public double MemoryUsageMb { get; set; }
        public bool IsUsbIpChannelActive { get; set; }
        public string? DetectedUsbHardwareId { get; set; }
    }
}
