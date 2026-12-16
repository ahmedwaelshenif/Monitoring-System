using Application.Common.Exceptions;
using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Specifications;
using DocumentFormat.OpenXml.Office.CustomUI;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Vml.Office;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;

namespace Application.Services
{
    public class VisitorService : IVisitorService
    {

        private readonly IUnitOfWork _unitOfWork;

        private readonly IImageStorage _imageStorage;
        public VisitorService(IUnitOfWork unitOfWork, IImageStorage imageStorage)
        {
            _unitOfWork = unitOfWork;
            _imageStorage = imageStorage;
        }

        public async Task CreateAsync(Visitor visitor)
        {
            await _unitOfWork.Repository<Visitor>().AddAsync(visitor);
            await _unitOfWork.SaveChangesAsync();
        }

       




        public async Task<PagedResponseDto<VisitorResponseDto>> GetAllAsync(int pageNumber, int pageSize,bool active)
        {
            var filter = new VisitorFilterDto { PageNumber = pageNumber, PageSize = pageSize, Active = active };
            var result = await SearchAsync(filter);

            return result;
        }


        public async Task SetActiveStatusAsync(int id,bool state)
        {
            var visitor = await _unitOfWork.Repository<Visitor>().GetByIdAsync(id);

            if (visitor == null)
                throw new KeyNotFoundException("Member not found");


            if (state == visitor.Active)
                throw new ConflictException("The active status is already set to the requested value.");

            visitor.Active = state;
            _unitOfWork.Repository<Visitor>().Update(visitor);
            await _unitOfWork.SaveChangesAsync();
        }

      

        public async Task PermanentDeleteAsync(int id)
        {
            var visitor = await _unitOfWork.Repository<Visitor>().GetByIdAsync(id);
            if (visitor == null)
                throw new KeyNotFoundException("Member not found");

            var candidatePaths = new[] { visitor.FaceImagePath, visitor.IdImagePath };
            _unitOfWork.Repository<Visitor>().Delete(visitor);
            await _unitOfWork.SaveChangesAsync();
            await DeleteUnusedImagesAsync(candidatePaths);
        }

        public async Task<int> DeleteExpiredAsync(DateTime utcNow)
        {
            var expiredVisitors = (await _unitOfWork.Repository<Visitor>()
                .GetAllAsync(v => v.MembershipEndDate <= utcNow)).ToList();

            if (expiredVisitors.Count == 0)
                return 0;

            var candidatePaths = expiredVisitors
                .SelectMany(v => new[] { v.FaceImagePath, v.IdImagePath })
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct()
                .ToList();

            _unitOfWork.Repository<Visitor>().DeleteRange(expiredVisitors);
            await _unitOfWork.SaveChangesAsync();
            await DeleteUnusedImagesAsync(candidatePaths);

            return expiredVisitors.Count;
        }

        public async Task<PagedResponseDto<VisitorResponseDto>> SearchAsync(VisitorFilterDto request)
        {
            var specification = new VisitorSpecification(request);

            var visitor = await _unitOfWork.Repository<Visitor>()
                .ListAsync(specification, GetVisitorsSelector());

            var totalCount = await _unitOfWork.Repository<Visitor>()
                .CountAsync(specification);

            foreach (var item in visitor)
            {
                item.FaceImageBase64 = await _imageStorage.ReadAsBase64Async(item.FaceImagePath);
            }

            return new PagedResponseDto<VisitorResponseDto>
            {
                Items = visitor,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = totalCount
            };
        }

        public async Task<PagedResponseDto<VisitorResponseDto>> GetVisitorsbyLab(int Labid, PagedRequestDto pagination)
        {
            var filter =
                        new VisitorFilterDto { labId = Labid, PageNumber = pagination.PageNumber, PageSize = pagination.PageSize };

            var res = await SearchAsync(filter);
            return res;
        }

        public async Task AddLabAsync(int visitorId, int labId)
        {

            var visitor = await _unitOfWork.Repository<Visitor>().GetEntityWithSpecAsync(
            new VisitorSpecification(
                new VisitorFilterDto { Id = visitorId},
                l=>l.Labs
            ));
            if (visitor == null)
                throw new KeyNotFoundException("Member doesn't exist");

            if (!visitor.Active)
                throw new BusinessRuleException("Member is Inactive");


            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(labId);
            if (lab == null)
                throw new KeyNotFoundException("Lab doesn't exist");

            if (!lab.Active)
                throw new BusinessRuleException("Lab is Inactive");

            if (visitor.Labs.Any(l => l.Id == lab.Id))
                throw new ConflictException("Member already registered in lab");

            visitor.Labs.Add(lab);
            await _unitOfWork.SaveChangesAsync();
        }
        public async Task<VisitorResponseDto> GetByID (int visitorId)
        {
            VisitorSpecification spec = new(new VisitorFilterDto { Id = visitorId },l=>l.Labs);
            VisitorResponseDto ?visitor = await _unitOfWork.Repository<Visitor>().GetProjectedEntityWithSpecAsync(spec,GetVisitorDetailsSelector());
            if (visitor == null)
            {
                throw new KeyNotFoundException("This visitor does not exist");
            }

            
            visitor.FaceImageBase64 = await _imageStorage.ReadAsBase64Async(visitor.FaceImagePath);
            visitor.IdImageBase64 = await _imageStorage.ReadAsBase64Async(visitor.IdImagePath);
            
            return visitor;
            
        }

        public async Task RemoveLabAsync(int visitorId, int labId)
        {

            var visitor = await _unitOfWork.Repository<Visitor>().GetEntityWithSpecAsync(
                new VisitorSpecification(
                    new VisitorFilterDto { Id=visitorId },
                    l=>l.Labs
                ));
            if (visitor == null)
                throw new KeyNotFoundException("Member doesn't exist");


            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(labId);
            if (lab == null)
                throw new KeyNotFoundException("Lab doesn't exist");


            if (!visitor.Labs.Any(l => l.Id == lab.Id))
                throw new BusinessRuleException("Member isn't registered in lab");

            visitor.Labs.Remove(lab);
            await _unitOfWork.SaveChangesAsync();
        }

        // Helper Methods

        private static Expression<Func<Visitor, VisitorResponseDto>> GetVisitorsSelector()
        {
            return a => new VisitorResponseDto
            {
               
                MemberId = a.MemberId,
                AcademicYear = a.AcademicYear,
                FaceImagePath = a.FaceImagePath,
                Email = a.Email,
                Active = a.Active,
                Id=a.Id,
                FullName=a.FullName,
                MembershipStartDate = a.MembershipStartDate,
                MembershipEndDate = a.MembershipEndDate
            };
        }
        private static Expression<Func<Visitor, VisitorResponseDto>> GetVisitorDetailsSelector()
        {
            return a => new VisitorResponseDto
            {
                Id = a.Id,
                MemberId = a.MemberId,
                AcademicYear = a.AcademicYear,
                FullName = a.FullName,
                FaceImagePath = a.FaceImagePath,
                IdImagePath = a.IdImagePath,
                Email = a.Email,
                Active = a.Active,
                MembershipStartDate=a.MembershipStartDate,
                MembershipEndDate=a.MembershipEndDate
            };
        }


        private async Task DeleteUnusedImagesAsync(IEnumerable<string> candidatePaths)
        {
            var paths = candidatePaths
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct()
                .ToList();

            if (paths.Count == 0)
                return;

            var visitorsUsingPaths = await _unitOfWork.Repository<Visitor>()
                .GetAllAsync(v => paths.Contains(v.FaceImagePath) || paths.Contains(v.IdImagePath));

            var requestsUsingPaths = await _unitOfWork.Repository<Registration_Request>()
                .GetAllAsync(r => paths.Contains(r.FaceImagePath) || paths.Contains(r.IdImagePath));

            var stillUsed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var v in visitorsUsingPaths)
            {
                if (!string.IsNullOrWhiteSpace(v.FaceImagePath)) stillUsed.Add(v.FaceImagePath);
                if (!string.IsNullOrWhiteSpace(v.IdImagePath)) stillUsed.Add(v.IdImagePath);
            }
            foreach (var r in requestsUsingPaths)
            {
                if (!string.IsNullOrWhiteSpace(r.FaceImagePath)) stillUsed.Add(r.FaceImagePath);
                if (!string.IsNullOrWhiteSpace(r.IdImagePath)) stillUsed.Add(r.IdImagePath);
            }

            foreach (var path in paths.Where(p => !stillUsed.Contains(p)))
            {
                await _imageStorage.DeleteAsync(path);
            }
        }


    }
}
