using Application.Common.Exceptions;
using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Specifications;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Web;

namespace Application.Services
{
    public class DashboardAccountService : IDashboardAccountService
    {
        private readonly UserManager<DashboardAccount> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;
        private readonly IEmailService _emailService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<DashboardAccountService> _logger;

        public DashboardAccountService(
            IUnitOfWork unitOfWork,
            UserManager<DashboardAccount> userManager,
            RoleManager<IdentityRole<int>> roleManager,
            IEmailService emailService,
            ILogger<DashboardAccountService> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _roleManager = roleManager;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<DashboardAccountResponseDto> CreateAsync(DashboardAccountRequestDto account)
        {
            var normalizedEmail = account.Email.Trim();
            var existing = await _userManager.FindByEmailAsync(normalizedEmail);
            if (existing is not null)
                throw new ConflictException("Email already registered.");

            if (account.LabIds is null || account.LabIds.Count == 0)
                throw new BusinessRuleException("At least one lab must be assigned.");

            var distinctLabIds = account.LabIds.Distinct().ToList();
            var labs = (await _unitOfWork.Repository<Lab>()
                .GetAllTrackedAsync(l => distinctLabIds.Contains(l.Id) && l.Active))
                .ToList();

            if (labs.Count != distinctLabIds.Count)
                throw new KeyNotFoundException("One or more selected labs do not exist or are inactive.");

            var roleName = RoleNames.FromEnum(account.Role);
            await EnsureRoleExistsAsync(roleName);

            var entity = new DashboardAccount
            {
                FullName = account.FullName.Trim(),
                Email = normalizedEmail,
                UserName = normalizedEmail,
                IsActive = true,
                LockoutEnabled = true,
                CreatedAtUtc = DateTime.UtcNow,
                Labs = labs
            };

            var createResult = await _userManager.CreateAsync(entity, account.Password);
            if (!createResult.Succeeded)
            {
                if (createResult.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
                    throw new ConflictException("Email already registered.");

                throw new BusinessRuleException(FormatIdentityErrors(createResult));
            }

            var roleResult = await _userManager.AddToRoleAsync(entity, roleName);
            if (!roleResult.Succeeded)
                throw new BusinessRuleException(FormatIdentityErrors(roleResult));

            await TrySendConfirmationEmailAsync(entity);

            _logger.LogInformation("Created dashboard account id {AccountId} with role {Role}.", entity.Id, roleName);

            return MapToDto(entity, [roleName]);
        }

        public async Task<DashboardAccountResponseDto> GetByIdAsync(int id)
        {
            var entity = await _userManager.FindByIdAsync(id.ToString())
                ?? throw new KeyNotFoundException($"Account with id {id} is not found.");

            var roles = await _userManager.GetRolesAsync(entity);
            return MapToDto(entity, roles);
        }

        public async Task<PagedResponseDto<DashboardAccountResponseDto>> GetAllAsync(int pageNumber, int pageSize)
        {
            var result = await _unitOfWork.Repository<DashboardAccount>().GetPagedAsync(
                pageNumber,
                pageSize,
                a => a);

            var items = new List<DashboardAccountResponseDto>();
            foreach (var account in result.Items)
            {
                var roles = await _userManager.GetRolesAsync(account);
                items.Add(MapToDto(account, roles));
            }

            return new PagedResponseDto<DashboardAccountResponseDto>
            {
                Items = items,
                TotalCount = result.TotalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        public async Task SetActiveStatusAsync(int id, bool state, int actingUserId)
        {
            if (id == actingUserId && !state)
                throw new BusinessRuleException("You cannot deactivate your own account.");

            var entity = await _userManager.FindByIdAsync(id.ToString())
                ?? throw new KeyNotFoundException($"Account with id {id} is not found.");

            if (await _userManager.IsInRoleAsync(entity, RoleNames.Admin))
                throw new BusinessRuleException("Can't change Active Status for an admin.");

            if (state == entity.IsActive)
                throw new ConflictException("The active status is already set to the requested value.");

            entity.IsActive = state;
            entity.UpdatedAtUtc = DateTime.UtcNow;

            if (!state)
            {
                // Lock out immediately and rotate security stamp to invalidate active tokens.
                entity.LockoutEnabled = true;
                entity.LockoutEnd = DateTimeOffset.MaxValue;
                await _userManager.UpdateSecurityStampAsync(entity);
            }
            else
            {
                entity.LockoutEnd = null;
                await _userManager.ResetAccessFailedCountAsync(entity);
            }

            var result = await _userManager.UpdateAsync(entity);
            if (!result.Succeeded)
                throw new BusinessRuleException(FormatIdentityErrors(result));

            _logger.LogInformation("Account id {AccountId} active status changed to {IsActive} by user id {ActingUserId}.",
                id, state, actingUserId);
        }

        public async Task UpdateAsync(int id, UpdateDashboardAccountDto update, int actingUserId)
        {
            var acc = await _userManager.FindByIdAsync(id.ToString())
                ?? throw new KeyNotFoundException($"Account with id {id} is not found.");

            bool securityStampNeedsRotation = false;

            if (update.FullName is not null)
            {
                var trimmedName = update.FullName.Trim();
                if (string.IsNullOrWhiteSpace(trimmedName))
                    throw new BusinessRuleException("FullName cannot be empty.");

                acc.FullName = trimmedName;
            }

            if (update.Role.HasValue)
            {
                if (id == actingUserId)
                    throw new BusinessRuleException("You cannot modify your own role.");

                var isCurrentlyAdmin = await _userManager.IsInRoleAsync(acc, RoleNames.Admin);
                if (isCurrentlyAdmin)
                    throw new BusinessRuleException("Can't change the role of an admin.");

                var newRoleName = RoleNames.FromEnum(update.Role.Value);
                await EnsureRoleExistsAsync(newRoleName);

                var currentRoles = await _userManager.GetRolesAsync(acc);
                if (currentRoles.Count > 0)
                {
                    var removeResult = await _userManager.RemoveFromRolesAsync(acc, currentRoles);
                    if (!removeResult.Succeeded)
                        throw new BusinessRuleException(FormatIdentityErrors(removeResult));
                }

                var addResult = await _userManager.AddToRoleAsync(acc, newRoleName);
                if (!addResult.Succeeded)
                    throw new BusinessRuleException(FormatIdentityErrors(addResult));

                securityStampNeedsRotation = true;
            }

            if (update.LabIds is not null)
            {
                var distinctLabIds = update.LabIds.Distinct().ToList();
                if (distinctLabIds.Count == 0)
                    throw new BusinessRuleException("At least one lab must be assigned.");

                var trackedAccount = await _unitOfWork.Repository<DashboardAccount>()
                    .GetEntityWithSpecAsync(new AccountSpecification(new AccountFilterDto { Id = id }, a => a.Labs));

                if (trackedAccount is null)
                    throw new KeyNotFoundException($"Account with id {id} is not found.");

                var labs = (await _unitOfWork.Repository<Lab>()
                    .GetAllTrackedAsync(l => distinctLabIds.Contains(l.Id) && l.Active))
                    .ToList();

                if (labs.Count != distinctLabIds.Count)
                    throw new KeyNotFoundException("One or more selected labs do not exist or are inactive.");

                trackedAccount.Labs.Clear();
                foreach (var lab in labs)
                    trackedAccount.Labs.Add(lab);

                await _unitOfWork.SaveChangesAsync();
            }

            acc.UpdatedAtUtc = DateTime.UtcNow;
            var updateResult = await _userManager.UpdateAsync(acc);
            if (!updateResult.Succeeded)
                throw new BusinessRuleException(FormatIdentityErrors(updateResult));

            if (securityStampNeedsRotation)
                await _userManager.UpdateSecurityStampAsync(acc);
        }

        public async Task RequestEmailChangeAsync(int id, RequestEmailChangeDto request, int actingUserId)
        {
            var acc = await _userManager.FindByIdAsync(id.ToString())
                ?? throw new KeyNotFoundException($"Account with id {id} is not found.");

            var newEmail = request.NewEmail.Trim();
            if (string.Equals(acc.Email, newEmail, StringComparison.OrdinalIgnoreCase))
                throw new ConflictException("The new email matches the current email.");

            var existing = await _userManager.FindByEmailAsync(newEmail);
            if (existing is not null && existing.Id != id)
                throw new ConflictException("Email already used.");

            var token = await _userManager.GenerateChangeEmailTokenAsync(acc, newEmail);
            try
            {
                await _emailService.SendEmailAsync(
                    newEmail,
                    "Confirm Your Email Change",
                    $"<p>Use the following token to confirm changing your email address to {HttpUtility.HtmlEncode(newEmail)}:</p><p><strong>{HttpUtility.HtmlEncode(token)}</strong></p>");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email change confirmation for account id {AccountId}.", id);
            }
        }

        public async Task DeleteAsync(int id, int actingUserId)
        {
            if (id == actingUserId)
                throw new BusinessRuleException("You cannot delete your own account.");

            var acc = await _userManager.FindByIdAsync(id.ToString())
                ?? throw new KeyNotFoundException($"Account with id {id} is not found.");

            if (await _userManager.IsInRoleAsync(acc, RoleNames.Admin))
                throw new BusinessRuleException("Cannot delete an Admin.");

            var result = await _userManager.DeleteAsync(acc);
            if (!result.Succeeded)
                throw new BusinessRuleException(FormatIdentityErrors(result));

            _logger.LogInformation("Deleted account id {AccountId} by user id {ActingUserId}.", id, actingUserId);
        }

        public async Task<PagedResponseDto<DashboardAccountResponseDto>> SearchAsync(AccountFilterDto request)
        {
            var specification = new AccountSpecification(request);

            var accounts = await _unitOfWork.Repository<DashboardAccount>()
                .ListAsync(specification, a => a);

            var totalCount = await _unitOfWork.Repository<DashboardAccount>()
                .CountAsync(specification);

            var items = new List<DashboardAccountResponseDto>();
            foreach (var account in accounts)
            {
                var roles = await _userManager.GetRolesAsync(account);
                var roleEnum = RoleNames.ToEnum(roles.FirstOrDefault() ?? RoleNames.User);

                if (request.role.HasValue && roleEnum != request.role.Value)
                    continue;

                items.Add(MapToDto(account, roles));
            }

            return new PagedResponseDto<DashboardAccountResponseDto>
            {
                Items = items,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = request.role.HasValue ? items.Count : totalCount
            };
        }

        private async Task EnsureRoleExistsAsync(string roleName)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
                await _roleManager.CreateAsync(new IdentityRole<int>(roleName));
        }

        private async Task TrySendConfirmationEmailAsync(DashboardAccount user)
        {
            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                await _emailService.SendEmailAsync(
                    user.Email!,
                    "Confirm Your Dashboard Account Email",
                    $"<p>Welcome, {HttpUtility.HtmlEncode(user.FullName)}!</p><p>Use the following token to confirm your email:</p><p><strong>{HttpUtility.HtmlEncode(token)}</strong></p>");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not send email confirmation for newly created account id {AccountId}.", user.Id);
            }
        }

        private static string FormatIdentityErrors(IdentityResult result) =>
            string.Join(" ", result.Errors.Select(e => e.Description));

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
}
