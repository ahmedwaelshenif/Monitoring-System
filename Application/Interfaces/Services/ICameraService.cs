using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;

namespace Application.Interfaces.Services
{
    public interface ICameraService
    {
        Task CreateAsync(CameraRequestDto dto);
        Task<CameraResponseDto> GetByIdAsync(int id);
        Task<CameraStreamInfoDto> GetStreamInfoAsync(int id);
        Task<PagedResponseDto<CameraResponseDto>> GetAllAsync(int pageNumber, int pageSize, bool isActive);
        Task<PagedResponseDto<CameraResponseDto>> GetByLabAsync(int labId, int pageNumber, int pageSize, bool? isActive = true);
        Task<PagedResponseDto<CameraResponseDto>> SearchAsync(CameraFilterDto filter);
        Task UpdateAsync(int id, UpdateCameraDto dto);
        Task AssignLabAsync(int id, int labId);
        Task SoftDeleteAsync(int id);
        Task RestoreAsync(int id);
        Task PermanentDeleteAsync(int id);
    }
}
