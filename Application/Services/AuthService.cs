using Application.Common.Exceptions;
using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Web;

namespace Application.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<DashboardAccount> _userManager;
    private readonly SignInManager<DashboardAccount> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<DashboardAccount> userManager,
        SignInManager<DashboardAccount> signInManager,
        ITokenService tokenService,
        IEmailService emailService,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
        {
            _logger.LogWarning("Failed login attempt for email hash {EmailHash}.", email.ToUpperInvariant().GetHashCode());
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            _logger.LogWarning("Locked-out login attempt for user id {UserId}.", user.Id);
            throw new UnauthorizedAccessException("Account is temporarily locked. Please try again later.");
        }

        if (signInResult.IsNotAllowed)
        {
            _logger.LogWarning("Login blocked (not allowed) for user id {UserId}.", user.Id);
            throw new UnauthorizedAccessException("Email address must be confirmed before signing in.");
        }

        if (!signInResult.Succeeded)
        {
            _logger.LogWarning("Invalid credentials for user id {UserId}.", user.Id);
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAtUtc) = _tokenService.CreateAccessToken(user, roles);

        _logger.LogInformation("Successful login for user id {UserId}.", user.Id);

        return new AuthResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            Account = MapToDto(user, roles)
        };
    }

    public async Task ConfirmEmailAsync(ConfirmEmailRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null)
            throw new BusinessRuleException("Invalid email confirmation request.");

        var result = await _userManager.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
            throw new BusinessRuleException("Email confirmation failed or token is invalid/expired.");

        user.UpdatedAtUtc = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        // Always return silently to prevent user enumeration.
        if (user is null || !user.IsActive)
            return;

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = HttpUtility.UrlEncode(token);
        var encodedEmail = HttpUtility.UrlEncode(user.Email);

        try
        {
            await _emailService.SendEmailAsync(
                user.Email!,
                "Password Reset Request",
                $"<p>Use the following token to reset your password:</p><p><strong>{HttpUtility.HtmlEncode(token)}</strong></p><p>Or include parameters: email={encodedEmail}&amp;token={encodedToken}</p>");
        }
        catch (Exception ex)
        {
            // Do not leak email configuration or delivery failures to callers.
            _logger.LogError(ex, "Failed to send password reset email for user id {UserId}.", user.Id);
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
            throw new BusinessRuleException("Password reset failed or token is invalid/expired.");

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new BusinessRuleException($"Password reset failed: {errors}");
        }

        await _userManager.UpdateSecurityStampAsync(user);
        await _userManager.ResetAccessFailedCountAsync(user);
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException($"Account with id {userId} is not found.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Account is deactivated.");

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new BusinessRuleException($"Password change failed: {errors}");
        }

        await _userManager.UpdateSecurityStampAsync(user);
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
    }

    public async Task ConfirmEmailChangeAsync(ConfirmEmailChangeRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString())
            ?? throw new BusinessRuleException("Invalid email change confirmation request.");

        var newEmail = request.NewEmail.Trim();
        var existingUser = await _userManager.FindByEmailAsync(newEmail);
        if (existingUser is not null && existingUser.Id != user.Id)
            throw new ConflictException("Email already registered.");

        var result = await _userManager.ChangeEmailAsync(user, newEmail, request.Token);
        if (!result.Succeeded)
            throw new BusinessRuleException("Email change failed or token is invalid/expired.");

        await _userManager.SetUserNameAsync(user, newEmail);
        await _userManager.UpdateSecurityStampAsync(user);
        user.UpdatedAtUtc = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
    }

    public async Task<DashboardAccountResponseDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException($"Account with id {userId} is not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return MapToDto(user, roles);
    }

    private static DashboardAccountResponseDto MapToDto(DashboardAccount entity, IList<string> roles)
    {
        var roleName = roles.FirstOrDefault() ?? RoleNames.User;
        return new DashboardAccountResponseDto
        {
            Id = entity.Id,
            FullName = entity.FullName,
            Email = entity.Email ?? string.Empty,
            EmailConfirmed = entity.EmailConfirmed,
            Role = RoleNames.ToEnum(roleName),
            IsActive = entity.IsActive,
            CreatedAtUtc = entity.CreatedAtUtc
        };
    }
}
