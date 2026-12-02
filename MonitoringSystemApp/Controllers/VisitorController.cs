using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Services;
using Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace MonitoringSystemApp.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class VisitorController : ControllerBase
    {
        private readonly IVisitorService _visitorService;
        public VisitorController(IVisitorService visitorService) {
            _visitorService = visitorService;        
        }


        [HttpGet("search")]
        public async Task<ActionResult<PagedResponseDto<VisitorResponseDto>>> Search([FromQuery] VisitorFilterDto request)
        {
            var result = await _visitorService.SearchAsync(request);

            return Ok(result);
        }


        [HttpGet("Active")]
        public async Task<IActionResult> GetAllActive(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _visitorService.GetAllAsync(
                pageNumber, pageSize, true);

            return Ok(result);
        }
        [HttpGet("inactive")]
        public async Task<IActionResult> GetAllInActive(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10
            )
        {
            var result = await _visitorService.GetAllAsync(
                pageNumber, pageSize, false);

            return Ok(result);
        }

        
        [HttpDelete("{id}")]
        public async Task<IActionResult> SoftDelete(int id)
        {

            await _visitorService.SetActiveStatusAsync(id,false);
            return NoContent();
        }

        [HttpPut("{id}/restore")]
        public async Task<IActionResult> Restore(int id)
        {

            await _visitorService.SetActiveStatusAsync(id, true);
            
            return NoContent();
        }

        // Permanent Delete
        [HttpDelete("{id}/permanent")]
        public async Task<IActionResult> PermanentDelete(int id)
        {

            await _visitorService.PermanentDeleteAsync(id);
            
            return NoContent();
        }

        [HttpPost("{visitorId}/labs/{labId}")]
        public async Task<IActionResult> AddLab(int visitorId, int labId)
        {

            await _visitorService.AddLabAsync(visitorId, labId);
            return NoContent();

        }

        [HttpDelete("{visitorId}/labs/{labId}")]
        public async Task<IActionResult> RemoveLab(int visitorId, int labId)
        {

            await _visitorService.RemoveLabAsync(visitorId, labId);
            return NoContent();

        }

        [HttpGet("Lab/{labId}")]

        public async Task<IActionResult> GetVisitorsbyLab(int labId, [FromQuery] PagedRequestDto pagination )
        {
            var result = await _visitorService.GetVisitorsbyLab(labId, pagination);
            return Ok(result);

        }
        [HttpGet("{Id}")]

        public async Task<IActionResult> GetById(int Id )
        {
            var result = await _visitorService.GetByID(Id);
            return Ok(result);

        }


    }
}
