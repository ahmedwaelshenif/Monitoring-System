using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.RequestDtos
{
    public class CameraRequestDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string FrigateName { get; set; } = string.Empty;

        [Required]
        public string RtspUrl { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Channel must be a positive number.")]
        public int Channel { get; set; }

        [Required]
        public string Password { get; set; } = string.Empty;

        public bool UseTcp { get; set; } = true;

        [Required]
        public int LabId { get; set; }
    }
}
