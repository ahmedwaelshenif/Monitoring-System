using Application.Common.Exceptions;
using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Specifications;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using System.Linq.Expressions;

namespace Application.Services
{
    public class CameraService : ICameraService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICameraPasswordProtector _passwordProtector;
        private readonly IConfiguration _configuration;

        public CameraService(
            IUnitOfWork unitOfWork,
            ICameraPasswordProtector passwordProtector,
            IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _passwordProtector = passwordProtector;
            _configuration = configuration;
        }

        public async Task CreateAsync(CameraRequestDto dto)
        {
            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(dto.LabId);
            if (lab == null)
                throw new KeyNotFoundException($"Lab with id {dto.LabId} not found.");

            if (!lab.Active)
                throw new BusinessRuleException("Cannot assign a camera to an inactive lab.");

            var frigateName = dto.FrigateName.Trim();
            var rtspUrl = dto.RtspUrl.Trim();

            if (!rtspUrl.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) &&
                !rtspUrl.StartsWith("rtsps://", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("RTSP URL must start with rtsp:// or rtsps://.");
            }

            if (await _unitOfWork.Repository<Camera>().AnyAsync(c => c.FrigateName == frigateName))
                throw new ConflictException($"A camera with FrigateName '{frigateName}' already exists.");

            if (await _unitOfWork.Repository<Camera>().AnyAsync(c => c.LabId == dto.LabId && c.Channel == dto.Channel))
                throw new ConflictException($"Channel {dto.Channel} is already assigned to another camera in lab {dto.LabId}.");

            var camera = new Camera
            {
                Name = dto.Name.Trim(),
                FrigateName = frigateName,
                RtspUrl = rtspUrl,
                Channel = dto.Channel,
                EncryptedPassword = _passwordProtector.Protect(dto.Password),
                UseTcp = dto.UseTcp,
                IsActive = true,
                LabId = dto.LabId
            };

            await _unitOfWork.Repository<Camera>().AddAsync(camera);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<CameraResponseDto> GetByIdAsync(int id)
        {
            var spec = new CameraSpecification(new CameraFilterDto { Id = id, IsActive = null }, c => c.Lab);
            var camera = await _unitOfWork.Repository<Camera>()
                .GetProjectedEntityWithSpecAsync(spec, SelectCamera());

            if (camera == null)
                throw new KeyNotFoundException($"Camera with id {id} not found.");

            return camera;
        }

        public async Task<CameraStreamInfoDto> GetStreamInfoAsync(int id)
        {
            var camera = await GetByIdAsync(id);
            var publicBaseUrl = (_configuration["Frigate:PublicBaseUrl"] ?? "http://localhost:5050").TrimEnd('/');
            var encodedName = Uri.EscapeDataString(camera.FrigateName);

            var wsBaseUrl = publicBaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? "wss://" + publicBaseUrl["https://".Length..]
                : publicBaseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    ? "ws://" + publicBaseUrl["http://".Length..]
                    : publicBaseUrl;

            return new CameraStreamInfoDto
            {
                CameraId = camera.Id,
                CameraName = camera.Name,
                FrigateName = camera.FrigateName,
                LabId = camera.LabId,
                LabName = camera.LabName,
                UseTcp = camera.UseTcp,
                IsActive = camera.IsActive,
                WebRtcUrl = $"{publicBaseUrl}/live/webrtc/api/webrtc?src={encodedName}",
                MseUrl = $"{wsBaseUrl}/live/mse/api/ws?src={encodedName}",
                HlsUrl = $"{publicBaseUrl}/live/hls/{encodedName}/index.m3u8",
                SnapshotUrl = $"{publicBaseUrl}/api/{encodedName}/latest.jpg"
            };
        }

        public async Task<PagedResponseDto<CameraResponseDto>> GetAllAsync(int pageNumber, int pageSize, bool isActive)
        {
            return await SearchAsync(new CameraFilterDto
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                IsActive = isActive
            });
        }

        public async Task<PagedResponseDto<CameraResponseDto>> GetByLabAsync(int labId, int pageNumber, int pageSize, bool? isActive = true)
        {
            var labExists = await _unitOfWork.Repository<Lab>().AnyAsync(l => l.Id == labId);
            if (!labExists)
                throw new KeyNotFoundException($"Lab with id {labId} not found.");

            return await SearchAsync(new CameraFilterDto
            {
                LabId = labId,
                PageNumber = pageNumber,
                PageSize = pageSize,
                IsActive = isActive
            });
        }

        public async Task<PagedResponseDto<CameraResponseDto>> SearchAsync(CameraFilterDto filter)
        {
            var spec = new CameraSpecification(filter, c => c.Lab);

            var items = await _unitOfWork.Repository<Camera>().ListAsync(spec, SelectCamera());
            var totalCount = await _unitOfWork.Repository<Camera>().CountAsync(spec);

            return new PagedResponseDto<CameraResponseDto>
            {
                Items = items,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize,
                TotalCount = totalCount
            };
        }

        public async Task UpdateAsync(int id, UpdateCameraDto dto)
        {
            var camera = await _unitOfWork.Repository<Camera>().GetByIdAsync(id);
            if (camera == null)
                throw new KeyNotFoundException($"Camera with id {id} not found.");

            var targetLabId = dto.LabId ?? camera.LabId;
            var targetChannel = dto.Channel ?? camera.Channel;

            if (dto.LabId.HasValue && dto.LabId.Value != camera.LabId)
            {
                var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(dto.LabId.Value);
                if (lab == null)
                    throw new KeyNotFoundException($"Lab with id {dto.LabId.Value} not found.");

                if (!lab.Active)
                    throw new BusinessRuleException("Cannot assign a camera to an inactive lab.");
            }

            if (!string.IsNullOrWhiteSpace(dto.FrigateName))
            {
                var newFrigateName = dto.FrigateName.Trim();
                if (newFrigateName != camera.FrigateName &&
                    await _unitOfWork.Repository<Camera>().AnyAsync(c => c.FrigateName == newFrigateName && c.Id != id))
                {
                    throw new ConflictException($"A camera with FrigateName '{newFrigateName}' already exists.");
                }

                camera.FrigateName = newFrigateName;
            }

            if (targetLabId != camera.LabId || targetChannel != camera.Channel)
            {
                if (await _unitOfWork.Repository<Camera>()
                    .AnyAsync(c => c.LabId == targetLabId && c.Channel == targetChannel && c.Id != id))
                {
                    throw new ConflictException($"Channel {targetChannel} is already assigned to another camera in lab {targetLabId}.");
                }
            }

            if (!string.IsNullOrWhiteSpace(dto.Name))
                camera.Name = dto.Name.Trim();

            if (!string.IsNullOrWhiteSpace(dto.RtspUrl))
            {
                var rtspUrl = dto.RtspUrl.Trim();
                if (!rtspUrl.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) &&
                    !rtspUrl.StartsWith("rtsps://", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException("RTSP URL must start with rtsp:// or rtsps://.");
                }

                camera.RtspUrl = rtspUrl;
            }

            if (dto.Channel.HasValue)
                camera.Channel = dto.Channel.Value;

            if (!string.IsNullOrWhiteSpace(dto.Password))
                camera.EncryptedPassword = _passwordProtector.Protect(dto.Password);

            if (dto.UseTcp.HasValue)
                camera.UseTcp = dto.UseTcp.Value;

            if (dto.IsActive.HasValue)
                camera.IsActive = dto.IsActive.Value;

            camera.LabId = targetLabId;

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task AssignLabAsync(int id, int labId)
        {
            await UpdateAsync(id, new UpdateCameraDto { LabId = labId });
        }

        public async Task SoftDeleteAsync(int id)
        {
            var camera = await _unitOfWork.Repository<Camera>().GetByIdAsync(id);
            if (camera == null)
                throw new KeyNotFoundException($"Camera with id {id} not found.");

            camera.IsActive = false;
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task RestoreAsync(int id)
        {
            var camera = await _unitOfWork.Repository<Camera>().GetByIdAsync(id);
            if (camera == null)
                throw new KeyNotFoundException($"Camera with id {id} not found.");

            camera.IsActive = true;
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task PermanentDeleteAsync(int id)
        {
            var camera = await _unitOfWork.Repository<Camera>().GetByIdAsync(id);
            if (camera == null)
                throw new KeyNotFoundException($"Camera with id {id} not found.");

            _unitOfWork.Repository<Camera>().Delete(camera);
            await _unitOfWork.SaveChangesAsync();
        }

        private static Expression<Func<Camera, CameraResponseDto>> SelectCamera() => camera => new CameraResponseDto
        {
            Id = camera.Id,
            Name = camera.Name,
            FrigateName = camera.FrigateName,
            RtspUrl = camera.RtspUrl,
            Channel = camera.Channel,
            UseTcp = camera.UseTcp,
            IsActive = camera.IsActive,
            LabId = camera.LabId,
            LabName = camera.Lab.Name
        };
    }
}
