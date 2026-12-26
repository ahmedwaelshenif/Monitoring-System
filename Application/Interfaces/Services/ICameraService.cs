using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;

namespace Application.Interfaces.Services
{
    public interface ICameraService
    {
        Task CreateAsync(CameraRequestDto dto);
        Task<CameraResponseDto> GetByIdAsync(int id, int userId, bool isAdmin);
        Task<CameraStreamInfoDto> GetStreamInfoAsync(int id, int userId, bool isAdmin);
        Task<PagedResponseDto<CameraResponseDto>> GetAllAsync(int pageNumber, int pageSize, bool isActive, int userId, bool isAdmin);
        Task<PagedResponseDto<CameraResponseDto>> GetByLabAsync(int labId, int pageNumber, int pageSize, bool? isActive, int userId, bool isAdmin);
        Task<PagedResponseDto<CameraResponseDto>> SearchAsync(CameraFilterDto filter, int userId, bool isAdmin);
        Task UpdateAsync(int id, UpdateCameraDto dto);
        Task AssignLabAsync(int id, int labId);
        Task SoftDeleteAsync(int id);
        Task RestoreAsync(int id);
        Task PermanentDeleteAsync(int id);
    }
}
