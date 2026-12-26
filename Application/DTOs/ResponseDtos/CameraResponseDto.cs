namespace Application.DTOs.ResponseDtos
{
    public class CameraResponseDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string FrigateName { get; set; } = string.Empty;

        public string RtspUrl { get; set; } = string.Empty;

        public int Channel { get; set; }

        public bool UseTcp { get; set; }

        public bool IsActive { get; set; }

        public int LabId { get; set; }

        public string LabName { get; set; } = string.Empty;
    }
}
