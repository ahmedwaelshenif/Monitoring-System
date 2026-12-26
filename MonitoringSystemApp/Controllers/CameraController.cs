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
    [Authorize]
    public class CameraController : ControllerBase
    {
        private readonly ICameraService _cameraService;
        private readonly IFrigateConfigGenerator _frigateConfigGenerator;

        public CameraController(ICameraService cameraService, IFrigateConfigGenerator frigateConfigGenerator)
        {
            _cameraService = cameraService;
            _frigateConfigGenerator = frigateConfigGenerator;
        }

        [HttpPost("create")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<IActionResult> CreateCamera([FromBody] CameraRequestDto dto)
        {
            await _cameraService.CreateAsync(dto);
            return NoContent();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CameraResponseDto>> GetById(int id)
        {
            var camera = await _cameraService.GetByIdAsync(id, GetActingUserId(), IsAdmin());
            return Ok(camera);
        }

        [HttpGet("{id}/stream-info")]
        public async Task<ActionResult<CameraStreamInfoDto>> GetStreamInfo(int id)
        {
            var info = await _cameraService.GetStreamInfoAsync(id, GetActingUserId(), IsAdmin());
            return Ok(info);
        }

        [HttpGet("frigate/config-preview")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<IActionResult> PreviewFrigateConfig(CancellationToken cancellationToken)
        {
            var yaml = await _frigateConfigGenerator.GenerateYamlAsync(cancellationToken);
            return Content(yaml, "text/plain");
        }

        [HttpPost("frigate/sync-config")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<IActionResult> SyncFrigateConfig(CancellationToken cancellationToken)
        {
            var (path, restarted) = await _frigateConfigGenerator.SyncAndRestartAsync(cancellationToken);
            return Ok(new
            {
                message = restarted
                    ? "Frigate config updated and restart triggered automatically."
                    : "Frigate config updated, but automatic restart failed. Ensure Frigate is running.",
                configPath = path,
                restartTriggered = restarted
            });
        }

        [HttpGet("active")]
        public async Task<ActionResult<PagedResponseDto<CameraResponseDto>>> GetAllActive(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _cameraService.GetAllAsync(pageNumber, pageSize, true, GetActingUserId(), IsAdmin());
            return Ok(result);
        }

        [HttpGet("inactive")]
        public async Task<ActionResult<PagedResponseDto<CameraResponseDto>>> GetAllInactive(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _cameraService.GetAllAsync(pageNumber, pageSize, false, GetActingUserId(), IsAdmin());
            return Ok(result);
        }

        [HttpGet("lab/{labId}")]
        public async Task<ActionResult<PagedResponseDto<CameraResponseDto>>> GetByLab(
            int labId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] bool? isActive = true)
        {
            var result = await _cameraService.GetByLabAsync(labId, pageNumber, pageSize, isActive, GetActingUserId(), IsAdmin());
            return Ok(result);
        }

        [HttpGet("search")]
        public async Task<ActionResult<PagedResponseDto<CameraResponseDto>>> Search([FromQuery] CameraFilterDto filter)
        {
            var result = await _cameraService.SearchAsync(filter, GetActingUserId(), IsAdmin());
            return Ok(result);
        }

        [HttpPatch("{id}")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<IActionResult> UpdateCamera(int id, [FromBody] UpdateCameraDto dto)
        {
            await _cameraService.UpdateAsync(id, dto);
            return NoContent();
        }

        [HttpPatch("{id}/lab/{labId}")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<IActionResult> AssignLab(int id, int labId)
        {
            await _cameraService.AssignLabAsync(id, labId);
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<IActionResult> SoftDelete(int id)
        {
            await _cameraService.SoftDeleteAsync(id);
            return NoContent();
        }

        [HttpPut("{id}/restore")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<IActionResult> Restore(int id)
        {
            await _cameraService.RestoreAsync(id);
            return NoContent();
        }

        [HttpDelete("{id}/permanent")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            await _cameraService.PermanentDeleteAsync(id);
            return NoContent();
        }

        private int GetActingUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claim, out var userId))
                throw new UnauthorizedAccessException("Invalid user identity.");
            return userId;
        }

        private bool IsAdmin() => User.IsInRole(RoleNames.Admin);
    }
}
