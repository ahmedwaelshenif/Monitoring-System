using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.RequestDtos
{
    public class UpdateDashboardAccountDto
    {
        [MaxLength(150)]
        public string? FullName { get; set; }

        [EnumDataType(typeof(Role))]
        public Role? Role { get; set; }

        public List<int>? LabIds { get; set; }
    }
}
