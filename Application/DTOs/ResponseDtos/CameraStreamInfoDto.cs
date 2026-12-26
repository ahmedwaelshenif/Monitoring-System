namespace Application.DTOs.ResponseDtos
{
    public class CameraStreamInfoDto
    {
        public int CameraId { get; set; }
        public string CameraName { get; set; } = string.Empty;
        public string FrigateName { get; set; } = string.Empty;
        public int LabId { get; set; }
        public string LabName { get; set; } = string.Empty;
        public bool UseTcp { get; set; }
        public bool IsActive { get; set; }
        public string WebRtcUrl { get; set; } = string.Empty;
        public string MseUrl { get; set; } = string.Empty;
        public string HlsUrl { get; set; } = string.Empty;
        public string SnapshotUrl { get; set; } = string.Empty;
    }
}
