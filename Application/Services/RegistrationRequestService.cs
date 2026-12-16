using Application.Common.Exceptions;
using Application.Common.Time;
using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Specifications;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Vml;
using DocumentFormat.OpenXml.Vml.Office;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Encodings.Web;

namespace Application.Services
{
    public class RegistrationRequestService : IRegistrationRequestService
    {
        private readonly IEmbeddingService _embeddingService;
        private readonly IEmailService _emailService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<RegistrationRequestService> _logger;

        private readonly IImageStorage _imageStorage;

        public RegistrationRequestService(
            IEmbeddingService embeddingService,
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            ILogger<RegistrationRequestService> logger,
            IImageStorage imageStorage
            )
        {
            _embeddingService = embeddingService;
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _logger = logger;
            _imageStorage = imageStorage;
        }

        public async Task CreateAsync(RegistrationRequestDto request)
        {
          
            bool exist = await _unitOfWork.Repository<Visitor>().AnyAsync(v => v.MemberId == request.MemberId);
            if (exist)
                throw new ConflictException("This member already has access to the permitted labs.");

            exist = await _unitOfWork.Repository<Visitor>().AnyAsync(v => v.Email == request.Email);
            if (exist)
                throw new ConflictException("This Email already has access to the permitted labs.");


            await ValidateImageAsync(request.FaceImage, "Face Image");
            await ValidateImageAsync(request.IdImage, "Id Image");

            var requests = await _unitOfWork.Repository<Registration_Request>().GetAllAsync(r => (r.Email == request.Email) && r.status == RequestStatus.Pending);
            _unitOfWork.Repository<Registration_Request>().DeleteRange(requests);

            var oldImagePaths = requests
                                .SelectMany(r => new[] { r.FaceImagePath, r.IdImagePath })
                                .Where(path => !string.IsNullOrWhiteSpace(path))
                                .Distinct()
                                .ToList();

            string ?FacePath = null;
            string? IdPath = null;
            try
            {

                // image save
                await using var FaceStream = request.FaceImage.OpenReadStream();
                FacePath = await _imageStorage.SaveJpegAsync(FaceStream, ImageCategory.Face);

                await using var IdStream = request.IdImage.OpenReadStream();
                IdPath = await _imageStorage.SaveJpegAsync(IdStream, ImageCategory.Id);


                Registration_Request req = ToEnity(request, FacePath, IdPath);
                await _unitOfWork.Repository<Registration_Request>().AddAsync(req);
                await _unitOfWork.SaveChangesAsync();


            }
            catch (Exception)
            {
                if (FacePath is not null)
                    await _imageStorage.DeleteAsync(FacePath);

                if (IdPath is not null)
                    await _imageStorage.DeleteAsync(IdPath);

                throw;
            }

            foreach (var path in oldImagePaths)
                try
                {
                    await DeleteImageIfUnusedAsync(path);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete unused image at {ImagePath}", path);
                }
        }


        public async Task AcceptAsync(ApproveRegistrationRequestDto dto)
        {
            Registration_Request? request = await _unitOfWork.Repository<Registration_Request>().GetByIdAsync(dto.Id);

            if (request == null)
                throw new KeyNotFoundException($"Registration request with id {dto.Id} is not found.");

            if (request.status != RequestStatus.Pending)
                throw new ConflictException("This registration request has already been processed.");



            var exists = await _unitOfWork.Repository<Visitor>().AnyAsync(v => v.MemberId == request.MemberId || v.Email==request.Email);
            if (exists)
                throw new ConflictException($"This member is already register");

            var startDate = dto.StartDate.NormalizeToUtc();
            var endDate = dto.EndDate.NormalizeToUtc();

            if (endDate <= startDate)
            {
                throw new BusinessRuleException("End date can not be less than start date ");
            }
            if (endDate < DateTime.UtcNow)
            {
                throw new BusinessRuleException("End date can not be in the past ");
            }

            Visitor visitor = await RequestToVisitor(request, dto);
            request.status = RequestStatus.Accepted;
            await _unitOfWork.Repository<Visitor>().AddAsync(visitor);
            await _unitOfWork.SaveChangesAsync();


            try
            {
                await _emailService.SendEmailAsync(
                            request.Email,
                            "Registration Approved",
                            $"""
                        <html>
                            <body>
                                <h2>Congratulations {request.FullName}!</h2>
                                <p>Your registration request has been approved.</p>
                            </body>
                        </html>
                        """
                      );

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send registration email to {Email}", request.Email);
            }
        }

        public async Task RejectAsync(int id,string ?reason)
        {
            Registration_Request? request = await _unitOfWork.Repository<Registration_Request>().GetByIdAsync(id);

            if (request == null)
                throw new KeyNotFoundException($"Registration request with id {id} is not found.");

            if (request.status != RequestStatus.Pending)
                throw new ConflictException("This registration request has already been processed.");


            
            request.status = RequestStatus.Rejected;
            await _unitOfWork.SaveChangesAsync();

            var reasonHtml = reason is null
                            ? ""
                            : $"<p><strong>Reason:</strong> {HtmlEncoder.Default.Encode(reason)}</p>";
            try
            {     
               await _emailService.SendEmailAsync(
                        request.Email,
                        "Registration Rejected",
                        $"""
                        <html>
                            <body>
                                <h2>Hello {request.FullName},</h2>
                                <p>Your registration request for Student ID {request.MemberId} has been rejected. Please submit a new request with clear and valid Information.</p>
                                {reasonHtml}
                            </body>
                        </html>
                        """
                    );
                
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send registration email to {Email}", request.Email);
            }
        }

        public async Task DeleteAsync(int id)
        {
            Registration_Request? entity = await _unitOfWork.Repository<Registration_Request>().GetByIdAsync(id);
            if (entity == null)
            {
                throw new KeyNotFoundException($"Registration request with id {id} is not found.");
            }
            _unitOfWork.Repository<Registration_Request>().Delete(entity);
            await _unitOfWork.SaveChangesAsync();
            await DeleteImageIfUnusedAsync(entity.FaceImagePath);
            await DeleteImageIfUnusedAsync(entity.IdImagePath);

        }

        public async Task<PagedResponseDto<RegistrationResponseDto>> GetAllAsync(int pageNumber, int pageSize)
        {
            var result = await _unitOfWork.Repository<Registration_Request>().GetPagedAsync(
                pageNumber,
                pageSize,
                GetAllRequestsSelector());

            foreach (var item in result.Items)
                item.FaceImageBase64 = await _imageStorage.ReadAsBase64Async(item.FaceImagePath);

            return new PagedResponseDto<RegistrationResponseDto>
            {
                Items = result.Items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = result.TotalCount
            };
        }
        public async Task<RegistrationResponseDto?> GetByIdAsync(int id)
        {
            var spec = new RegistrationRequestFilterDto { Id = id };
            var ret = await _unitOfWork.Repository<Registration_Request>().
                GetProjectedEntityWithSpecAsync(new RequestSpecification(spec),GetRequestDetailSelector());
            if (ret == null)
            {
                throw new KeyNotFoundException($"Registration request with id {id} is not found.");

            }
            ret.FaceImageBase64 = await _imageStorage.ReadAsBase64Async(ret.FaceImagePath);
            ret.IdImageBase64 = await _imageStorage.ReadAsBase64Async(ret.IdImagePath);
            return ret;
        }

        public async Task<PagedResponseDto<RegistrationResponseDto>> SearchAsync(RegistrationRequestFilterDto request)
        {
            var specification = new RequestSpecification(request);


            var requests = await _unitOfWork.Repository<Registration_Request>()
                .ListAsync(specification,GetAllRequestsSelector());

            foreach (var item in requests)
                item.FaceImageBase64 = await _imageStorage.ReadAsBase64Async(item.FaceImagePath);

            var totalCount = await _unitOfWork.Repository<Registration_Request>()
                .CountAsync(specification);

            return new PagedResponseDto<RegistrationResponseDto>
            {
                Items = requests,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = totalCount
            };
        }

        // Helper Methods


        private static Expression<Func<Registration_Request, RegistrationResponseDto>> GetAllRequestsSelector()
        {
            return a => new RegistrationResponseDto
            {
                AcademicYear = a.AcademicYear,
                Email = a.Email,
                FaceImagePath = a.FaceImagePath,
                MemberId = a.MemberId,
                status = a.status,
                SubmittedAt = a.SubmittedAt,
                Id = a.Id,
                FullName = a.FullName
            };
        }
        private static Expression<Func<Registration_Request, RegistrationResponseDto>> GetRequestDetailSelector()
        {
            return a => new RegistrationResponseDto
            {
                AcademicYear = a.AcademicYear,
                Email = a.Email,
                FaceImagePath = a.FaceImagePath,
                MemberId = a.MemberId,
                status = a.status,
                SubmittedAt = a.SubmittedAt,
                IdImagePath = a.IdImagePath,
                FullName=a.FullName,
                Id=a.Id
            };
        }
        private const long MaxImageSize = 5 * 1024 * 1024;

        private static async Task ValidateImageAsync(
            IFormFile? file,
            string fieldName)
        {
            if (file is null || file.Length == 0)
                throw new BusinessRuleException($"{fieldName} is required.");

            if (file.Length > MaxImageSize)
                throw new BusinessRuleException($"{fieldName} must be 5 MB or smaller.");

            var signature = new byte[3];

            await using var stream = file.OpenReadStream();

            var totalRead = 0;
            while (totalRead < signature.Length)
            {
                var read = await stream.ReadAsync(signature.AsMemory(totalRead));
                if (read == 0)
                    break;

                totalRead += read;
            }

            var isJpeg =
                totalRead == 3 &&
                signature[0] == 0xFF &&
                signature[1] == 0xD8 &&
                signature[2] == 0xFF;

            if (!isJpeg)
                throw new BusinessRuleException($"{fieldName} must be a JPEG image.");
        }
        private  Registration_Request ToEnity(RegistrationRequestDto dto,string facepath,string idpath)
        {
            Registration_Request ret = new();
            ret.AcademicYear = dto.AcademicYear;
            ret.Email = dto.Email;
            ret.FaceImagePath = facepath;
            ret.IdImagePath = idpath;
            ret.FullName = dto.FullName;
            ret.MemberId = dto.MemberId;
            ret.SubmittedAt = DateTime.UtcNow;

            return ret;
        }

        private async Task DeleteImageIfUnusedAsync(string path)
        {
            var usedByVisitor =
                await _unitOfWork.Repository<Visitor>()
                    .AnyAsync(v =>
                        v.FaceImagePath == path ||
                        v.IdImagePath == path);

            var usedByRequest =
                await _unitOfWork.Repository<Registration_Request>()
                    .AnyAsync(r =>
                        r.FaceImagePath == path ||
                        r.IdImagePath == path);

            if (!usedByVisitor && !usedByRequest)
                await _imageStorage.DeleteAsync(path);
        }
        private async Task<Visitor> RequestToVisitor(Registration_Request req,ApproveRegistrationRequestDto dto)
        {
            ArgumentNullException.ThrowIfNull(req);

            if (dto.LabIds == null || !dto.LabIds.Any())
                throw new BusinessRuleException(
                    "At least one lab must be assigned.");

            var distinctLabIds = dto.LabIds.Distinct().ToList();

            var labs = await _unitOfWork.Repository<Lab>()
                .GetAllTrackedAsync(l => distinctLabIds.Contains(l.Id) && l.Active);

            if (labs.Count() != distinctLabIds.Count)
                throw new BusinessRuleException(
                    "One or more selected labs do not exist or are inactive.");

            Visitor visitor = new()
            {
                FaceImagePath = req.FaceImagePath,
                IdImagePath = req.IdImagePath,
                MemberId = req.MemberId,
                FullName = req.FullName,
                AcademicYear = req.AcademicYear,
                Email = req.Email,
                Labs = labs.ToList(),
                MembershipStartDate = dto.StartDate.NormalizeToUtc(),
                MembershipEndDate = dto.EndDate.NormalizeToUtc()
            };
            await using var imageStream =
                await _imageStorage.OpenReadAsync(req.FaceImagePath);

            using var memoryStream = new MemoryStream();
            await imageStream.CopyToAsync(memoryStream);

            visitor.EmbeddingData =
                await _embeddingService.ExtractEmbeddingAsync(memoryStream.ToArray());
            return visitor;
        }


    }
}
