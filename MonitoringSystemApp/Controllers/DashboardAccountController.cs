using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Services;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MonitoringSystemApp.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Authorize(Roles = RoleNames.Admin)]
    public class DashboardAccountController : ControllerBase
    {
        private readonly IDashboardAccountService _dashboardAccountService;

        public DashboardAccountController(IDashboardAccountService dashboardAccountService)
        {
            _dashboardAccountService = dashboardAccountService;
        }

        [HttpGet("")]
        public async Task<ActionResult<PagedResponseDto<DashboardAccountResponseDto>>> GetAllDashboardAccounts(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _dashboardAccountService.GetAllAsync(pageNumber, pageSize);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<DashboardAccountResponseDto>> GetById(int id)
        {
            var result = await _dashboardAccountService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpGet("search")]
        public async Task<ActionResult<PagedResponseDto<DashboardAccountResponseDto>>> Search(
            [FromQuery] AccountFilterDto request)
        {
            var result = await _dashboardAccountService.SearchAsync(request);
            return Ok(result);
        }

        [HttpPost("create")]
        public async Task<ActionResult<DashboardAccountResponseDto>> CreateAccount(
            [FromBody] DashboardAccountRequestDto acc)
        {
            var created = await _dashboardAccountService.CreateAsync(acc);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteAccount(int id)
        {
            await _dashboardAccountService.DeleteAsync(id, GetActingUserId());
            return NoContent();
        }

        [HttpPatch("deactivate/{id:int}")]
        public async Task<IActionResult> DeactivateAccount(int id)
        {
            await _dashboardAccountService.SetActiveStatusAsync(id, false, GetActingUserId());
            return NoContent();
        }

        [HttpPatch("activate/{id:int}")]
        public async Task<IActionResult> ActivateAccount(int id)
        {
            await _dashboardAccountService.SetActiveStatusAsync(id, true, GetActingUserId());
            return NoContent();
        }

        [HttpPatch("{id:int}")]
        public async Task<IActionResult> UpdateAccount(int id, [FromBody] UpdateDashboardAccountDto dto)
        {
            await _dashboardAccountService.UpdateAsync(id, dto, GetActingUserId());
            return NoContent();
        }

        [HttpPost("{id:int}/change-email")]
        public async Task<IActionResult> RequestEmailChange(int id, [FromBody] RequestEmailChangeDto dto)
        {
            await _dashboardAccountService.RequestEmailChangeAsync(id, dto, GetActingUserId());
            return NoContent();
        }

        private int GetActingUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claim, out var userId))
                throw new UnauthorizedAccessException("Invalid user identity.");
            return userId;
        }
    }
}
