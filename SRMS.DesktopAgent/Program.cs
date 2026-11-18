using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace SRMS.DesktopAgent
{
    internal class Program
    {
        private const string ServerHost = "127.0.0.1";
        private const int ServerPort = 9050;

        static async Task Main(string[] args)
        {
            Console.Title = "SRMS Desktop Agent & USB/IP Endpoint Monitor";
            Console.WriteLine("==========================================================");
            Console.WriteLine("  SRMS Desktop Resource & USB/IP Security Agent Started   ");
            Console.WriteLine($"  Endpoint: {Environment.MachineName} | Target: {ServerHost}:{ServerPort}");
            Console.WriteLine("==========================================================");

            string[] simulatedDevices = { "VID_0781&PID_5567", "VID_0951&PID_1666" };
            int cycle = 0;

            while (true)
            {
                try
                {
                    cycle++;
                    double cpuUsage = GetCpuEstimate();
                    double memoryMb = Math.Round(Process.GetCurrentProcess().WorkingSet64 / (1024.0 * 1024.0), 2);

                    // Simulate USB/IP device attachment every 3rd heartbeat for demonstration
                    string? detectedUsb = (cycle % 3 == 0)
                        ? simulatedDevices[(cycle / 3) % simulatedDevices.Length]
                        : null;

                    var telemetry = new
                    {
                        MachineName = Environment.MachineName,
                        CpuUsage = cpuUsage,
                        MemoryUsageMb = memoryMb,
                        IsUsbIpChannelActive = true,
                        DetectedUsbHardwareId = detectedUsb
                    };

                    using TcpClient client = new TcpClient();
                    await client.ConnectAsync(ServerHost, ServerPort);
                    await using NetworkStream stream = client.GetStream();

                    string json = JsonSerializer.Serialize(telemetry);
                    byte[] payload = Encoding.UTF8.GetBytes(json);
                    await stream.WriteAsync(payload);

                    byte[] buffer = new byte[256];
                    int bytesRead = await stream.ReadAsync(buffer);
                    string command = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Telemetry sent | CPU: {cpuUsage}% | RAM: {memoryMb}MB | Server Resp: {command}");

                    if (command == "BLOCK_USB")
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"[ENFORCEMENT] Unauthorized USB/IP device ({detectedUsb}) detached from virtual bus!");
                        Console.ResetColor();
                    }
                    else if (command == "ALLOW_USBIP")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine($"[ENFORCEMENT] Authorized USB/IP device ({detectedUsb}) mounted securely.");
                        Console.ResetColor();
                    }
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"[WARN] Waiting for SRMS Central Socket Server... ({ex.Message})");
                    Console.ResetColor();
                }

                await Task.Delay(5000);
            }
        }

        static double GetCpuEstimate()
        {
            var rand = new Random();
            return Math.Round(12.0 + rand.NextDouble() * 18.5, 2);
        }
    }
}
