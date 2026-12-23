using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;

namespace Application.Interfaces.Services
{
    public interface IDashboardAccountService
    {
        Task<DashboardAccountResponseDto> CreateAsync(DashboardAccountRequestDto account);
        Task<DashboardAccountResponseDto> GetByIdAsync(int id);
        Task<PagedResponseDto<DashboardAccountResponseDto>> GetAllAsync(int pageNumber, int pageSize);
        Task UpdateAsync(int id, UpdateDashboardAccountDto update, int actingUserId);
        Task RequestEmailChangeAsync(int id, RequestEmailChangeDto request, int actingUserId);
        Task SetActiveStatusAsync(int id, bool state, int actingUserId);
        Task DeleteAsync(int id, int actingUserId);
        Task<PagedResponseDto<DashboardAccountResponseDto>> SearchAsync(AccountFilterDto request);
    }
}
