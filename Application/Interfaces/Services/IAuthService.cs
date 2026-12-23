using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;

namespace Application.Interfaces.Services;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task ConfirmEmailAsync(ConfirmEmailRequestDto request, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(int userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
    Task ConfirmEmailChangeAsync(ConfirmEmailChangeRequestDto request, CancellationToken cancellationToken = default);
    Task<DashboardAccountResponseDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
}
