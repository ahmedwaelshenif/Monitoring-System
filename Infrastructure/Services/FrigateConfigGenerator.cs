using Application.Interfaces.Services;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Text;

namespace Infrastructure.Services
{
    public class FrigateConfigGenerator : IFrigateConfigGenerator
    {
        private readonly AppDbContext _dbContext;
        private readonly ICameraPasswordProtector _passwordProtector;
        private readonly IConfiguration _configuration;

        public FrigateConfigGenerator(
            AppDbContext dbContext,
            ICameraPasswordProtector passwordProtector,
            IConfiguration configuration)
        {
            _dbContext = dbContext;
            _passwordProtector = passwordProtector;
            _configuration = configuration;
        }

        public async Task<string> GenerateYamlAsync(CancellationToken cancellationToken = default)
        {
            var cameras = await _dbContext.Cameras
                .AsNoTracking()
                .Include(c => c.Lab)
                .Where(c => c.IsActive && c.Lab.Active)
                .OrderBy(c => c.Id)
                .ToListAsync(cancellationToken);

            var mqttHost = _configuration["Frigate:MqttHost"] ?? "mosquitto";
            var mqttPort = _configuration.GetValue("Frigate:MqttPort", 1883);
            var detectFps = _configuration.GetValue("Frigate:DetectFps", 5);
            var motionRetainDays = _configuration.GetValue("Frigate:MotionRetainDays", 3);
            var eventRetainDays = _configuration.GetValue("Frigate:EventRetainDays", 7);

            var sb = new StringBuilder();

            sb.AppendLine("mqtt:");
            sb.AppendLine("  enabled: true");
            sb.AppendLine($"  host: {EscapeYaml(mqttHost)}");
            sb.AppendLine($"  port: {mqttPort}");
            sb.AppendLine();

            sb.AppendLine("detectors:");
            sb.AppendLine("  cpu1:");
            sb.AppendLine("    type: cpu");
            sb.AppendLine();

            sb.AppendLine("go2rtc:");
            sb.AppendLine("  streams:");
            if (cameras.Count == 0)
            {
                sb.AppendLine("    {}");
            }
            else
            {
                foreach (var camera in cameras)
                {
                    var streamUrl = BuildAuthenticatedRtspUrl(camera);
                    if (camera.UseTcp && !streamUrl.Contains("#transport=", StringComparison.OrdinalIgnoreCase))
                    {
                        streamUrl = $"{streamUrl}#transport=tcp";
                    }

                    sb.AppendLine($"    {camera.FrigateName}:");
                    sb.AppendLine($"      - {EscapeYaml(streamUrl)}");
                }
            }
            sb.AppendLine();

            sb.AppendLine("cameras:");
            if (cameras.Count == 0)
            {
                sb.AppendLine("  {}");
            }
            else
            {
                foreach (var camera in cameras)
                {
                    sb.AppendLine($"  {camera.FrigateName}:");
                    sb.AppendLine("    enabled: true");
                    sb.AppendLine("    ffmpeg:");
                    if (camera.UseTcp)
                    {
                        sb.AppendLine("      input_args:");
                        sb.AppendLine("        - -rtsp_transport");
                        sb.AppendLine("        - tcp");
                    }
                    sb.AppendLine("      inputs:");
                    sb.AppendLine($"        - path: rtsp://127.0.0.1:8554/{camera.FrigateName}");
                    sb.AppendLine("          roles:");
                    sb.AppendLine("            - detect");
                    sb.AppendLine("            - record");
                    sb.AppendLine("    detect:");
                    sb.AppendLine("      enabled: true");
                    sb.AppendLine($"      fps: {detectFps}");
                    sb.AppendLine("    objects:");
                    sb.AppendLine("      track:");
                    sb.AppendLine("        - person");
                    sb.AppendLine("    record:");
                    sb.AppendLine("      enabled: true");
                    sb.AppendLine("      retain:");
                    sb.AppendLine($"        days: {motionRetainDays}");
                    sb.AppendLine("        mode: motion");
                    sb.AppendLine("      events:");
                    sb.AppendLine("        retain:");
                    sb.AppendLine($"          default: {eventRetainDays}");
                    sb.AppendLine("          mode: active_objects");
                    sb.AppendLine("    snapshots:");
                    sb.AppendLine("      enabled: true");
                    sb.AppendLine("      bounding_box: true");
                    sb.AppendLine("      retain:");
                    sb.AppendLine($"        default: {eventRetainDays}");
                }
            }
            sb.AppendLine();
            sb.AppendLine("version: 0.14");

            return sb.ToString();
        }

        public async Task<string> WriteConfigFileAsync(CancellationToken cancellationToken = default)
        {
            var yaml = await GenerateYamlAsync(cancellationToken);
            var configuredPath = _configuration["Frigate:ConfigPath"] ?? "../frigate/config.yml";
            var fullPath = Path.GetFullPath(configuredPath);

            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(fullPath, yaml, Encoding.UTF8, cancellationToken);
            return fullPath;
        }

        private string BuildAuthenticatedRtspUrl(Camera camera)
        {
            if (string.IsNullOrWhiteSpace(camera.EncryptedPassword))
                return camera.RtspUrl;

            var uri = new Uri(camera.RtspUrl);
            if (string.IsNullOrWhiteSpace(uri.UserInfo))
            {
                // No username in RtspUrl (e.g., local unauthenticated MediaMTX test stream).
                // Keep URL as-is so test streams work seamlessly.
                return camera.RtspUrl;
            }

            var password = _passwordProtector.Unprotect(camera.EncryptedPassword);
            var username = uri.UserInfo.Split(':', 2)[0];

            var builder = new UriBuilder(uri)
            {
                UserName = username,
                Password = password
            };

            return builder.Uri.AbsoluteUri;
        }

        private static string EscapeYaml(string value)
        {
            var escaped = value.Replace("\\", "\\\\").Replace("\"", "\\\"");
            return $"\"{escaped}\"";
        }
    }
}
