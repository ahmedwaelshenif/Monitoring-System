using Application.Common.Exceptions;
using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Specifications;
using DocumentFormat.OpenXml.Drawing;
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

namespace Application.Services
{
    public class RegistrationRequestService : IRegistrationRequestService
    {
        private readonly IEmbeddingService _embeddingService;
        private readonly IEmailService _emailService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<RegistrationRequestService> _logger;

        public RegistrationRequestService(
            IEmbeddingService embeddingService,
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            ILogger<RegistrationRequestService> logger
            )
        {
            _embeddingService = embeddingService;
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _logger = logger;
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

            var requests = await _unitOfWork.Repository<Registration_Request>().GetAllAsync(r =>  (r.Email==request.Email) && r.status== RequestStatus.Pending);
            _unitOfWork.Repository<Registration_Request>().DeleteRange(requests);
            Registration_Request req = await ToEnity(request);
            await _unitOfWork.Repository<Registration_Request>().AddAsync(req);
            await _unitOfWork.SaveChangesAsync();
        }


        public async Task AcceptAsync(int id, List<int> LabIds)
        {
            Registration_Request? request = await _unitOfWork.Repository<Registration_Request>().GetByIdAsync(id);

            if (request == null)
                throw new KeyNotFoundException($"Registration request with id {id} is not found.");

            if (request.status != RequestStatus.Pending)
                throw new ConflictException("This registration request has already been processed.");



            var exists = await _unitOfWork.Repository<Visitor>().AnyAsync(v => v.MemberId == request.MemberId || v.Email==request.Email);
            if (exists)
                throw new ConflictException($"This member is already register");

            Visitor visitor = await RequestToVisitor(request, LabIds);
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

        public async Task RejectAsync(int id)
        {
            Registration_Request? request = await _unitOfWork.Repository<Registration_Request>().GetByIdAsync(id);

            if (request == null)
                throw new KeyNotFoundException($"Registration request with id {id} is not found.");

            if (request.status != RequestStatus.Pending)
                throw new InvalidOperationException("This registration request has already been processed.");


            
            request.status = RequestStatus.Rejected;
            await _unitOfWork.SaveChangesAsync();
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
        }

        public async Task<PagedResponseDto<RegistrationResponseDto>> GetAllAsync(int pageNumber, int pageSize)
        {
            var result = await _unitOfWork.Repository<Registration_Request>().GetPagedAsync(
                pageNumber,
                pageSize,
                GetAllRequestsSelector());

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
            return ret;
        }

        public async Task<PagedResponseDto<RegistrationResponseDto>> SearchAsync(RegistrationRequestFilterDto request)
        {
            var specification = new RequestSpecification(request);


            var requests = await _unitOfWork.Repository<Registration_Request>()
                .ListAsync(specification,GetAllRequestsSelector());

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
                FaceImage = a.FaceImage,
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
                FaceImage = a.FaceImage,
                MemberId = a.MemberId,
                status = a.status,
                SubmittedAt = a.SubmittedAt,
                IdImage = a.IdImage,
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

            // Check the file's actual bytes, not its user-supplied ContentType.
            var signature = new byte[8];

            await using var stream = file.OpenReadStream();
            var bytesRead = await stream.ReadAsync(signature.AsMemory(0, signature.Length));

            var isPng =
                bytesRead >= 8 &&
                signature.AsSpan(0, 8).SequenceEqual(
                    new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

            var isJpeg =
                bytesRead >= 3 &&
                signature[0] == 0xFF &&
                signature[1] == 0xD8 &&
                signature[2] == 0xFF;

            if (!isPng && !isJpeg)
                throw new InvalidOperationException(
                    $"{fieldName} must contain a valid JPEG or PNG image.");
        }
        private async Task<Registration_Request> ToEnity(RegistrationRequestDto dto)
        {
            Registration_Request ret = new();
            ret.AcademicYear = dto.AcademicYear;
            ret.Email = dto.Email;
            ret.FaceImage = await ConvertToBytesAsync(dto.FaceImage);
            ret.IdImage = await ConvertToBytesAsync(dto.IdImage);
            ret.FullName = dto.FullName;
            ret.MemberId = dto.MemberId;
            ret.SubmittedAt = DateTime.Now;

            return ret;
        }

        private RegistrationResponseDto ToDto(Registration_Request entity)
        {
            if (entity == null)
                return null;

            RegistrationResponseDto ret = new();

            ret.AcademicYear = entity.AcademicYear;
            ret.Email = entity.Email;
            ret.FaceImage = entity.FaceImage;
            ret.IdImage = [];
            ret.FullName = entity.FullName;
            ret.MemberId = entity.MemberId;
            ret.Id = entity.Id;
            ret.status = entity.status;
            ret.SubmittedAt = entity.SubmittedAt;

            return ret;
        }

        private async Task<byte[]> ConvertToBytesAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return Array.Empty<byte>();

            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }



        private async Task<Visitor> RequestToVisitor(Registration_Request req,List<int> labIds)
        {
            ArgumentNullException.ThrowIfNull(req);

            if (labIds == null || !labIds.Any())
                throw new BusinessRuleException(
                    "At least one lab must be assigned.");

            var distinctLabIds = labIds.Distinct().ToList();

            var labs = await _unitOfWork.Repository<Lab>()
                .GetAllTrackedAsync(l => distinctLabIds.Contains(l.Id) && l.Active);

            if (labs.Count() != distinctLabIds.Count)
                throw new BusinessRuleException(
                    "One or more selected labs do not exist or are inactive.");

            Visitor visitor = new()
            {
                FaceImage = req.FaceImage,
                IdImage = req.IdImage,
                MemberId = req.MemberId,
                FullName = req.FullName,
                AcademicYear = req.AcademicYear,
                Email = req.Email,
                Labs = labs.ToList()
            };

            visitor.EmbeddingData =
                await _embeddingService.ExtractEmbeddingAsync(req.FaceImage);

            return visitor;
        }


    }
}
