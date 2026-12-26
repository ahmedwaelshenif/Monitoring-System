using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.RequestDtos
{
    public class UpdateCameraDto
    {
        public string? Name { get; set; }

        public string? FrigateName { get; set; }

        public string? RtspUrl { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Channel must be a positive number.")]
        public int? Channel { get; set; }

        public string? Password { get; set; }

        public bool? UseTcp { get; set; }

        public bool? IsActive { get; set; }

        public int? LabId { get; set; }
    }
}
