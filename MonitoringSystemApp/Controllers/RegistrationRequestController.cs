using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Services;
using Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace MonitoringSystemApp.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class RegistrationRequestController : ControllerBase
    {
        private readonly IRegistrationRequestService _RegistrationRequestService;

        public RegistrationRequestController(IRegistrationRequestService registrationRequestService)
        {
            _RegistrationRequestService = registrationRequestService;
        }

        [HttpGet("")]

        public async Task<ActionResult<PagedResponseDto<RegistrationResponseDto>>> GetAllRegistrationRequests(
          [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            var result = await _RegistrationRequestService.GetAllAsync(pageNumber, pageSize);
            return Ok(result);
        }
        [HttpGet("{Id:int}")]

        public async Task<ActionResult<RegistrationResponseDto>> GetbyId(int id)
        {
            

              var result = await _RegistrationRequestService.GetByIdAsync(id);
              return Ok(result);

        }

        [HttpGet("search")]
        public async Task<ActionResult<PagedResponseDto<RegistrationResponseDto>>> Search([FromQuery] RegistrationRequestFilterDto request)
        {
            var result = await _RegistrationRequestService.SearchAsync(request);

            return Ok(result);
        }


        [HttpPost("")]
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<ActionResult> Add([FromForm] RegistrationRequestDto request)
        {

                await _RegistrationRequestService.CreateAsync(request);
<<<<<<< HEAD

            return NoContent();
=======
                

>>>>>>> 17250a44956c69ead92d1f3ac50d5654eece8bfd

            
        }


        [HttpPatch("reject/{id}")]
        public async Task<IActionResult> RejectRegistrationRequest(int id)
        {

            await _RegistrationRequestService.RejectAsync(id);
            return NoContent();
        }

        [HttpPatch("approve/{id}")]
        public async Task<IActionResult> ApproveRegistrationRequest(int id, [FromBody] List<int>LabIds)
        {
            
            await _RegistrationRequestService.AcceptAsync(id, LabIds);
            
            return NoContent();
        }

    }
}
