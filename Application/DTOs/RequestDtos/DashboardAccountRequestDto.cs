using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.RequestDtos
{
    public class DashboardAccountRequestDto
    {
        [Required]
        [MaxLength(150)]
        public string FullName { get; set; } = string.Empty;

        [EmailAddress]
        [Required]
        [MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(12)]
        [MaxLength(128)]
        public string Password { get; set; } = string.Empty;

        [EnumDataType(typeof(Role))]
        public Role Role { get; set; } = Role.User;

        public List<int> LabIds { get; set; } = new List<int>();
    }
}
