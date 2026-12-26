namespace Application.DTOs.RequestDtos
{
    public class CameraFilterDto : PagedRequestDto
    {
        public int? Id { get; set; }

        public string? Name { get; set; }

        public string? FrigateName { get; set; }

        public int? Channel { get; set; }

        public int? LabId { get; set; }

        public bool? IsActive { get; set; } = true;
    }
}
