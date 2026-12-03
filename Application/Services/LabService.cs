using Application.Common.Exceptions;
using Application.DTOs.RequestDtos;
using Application.DTOs.ResponseDtos;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Specifications;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Office2016.Excel;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace Application.Services
{
    public class LabService : ILabService
    {
        private readonly IUnitOfWork _unitOfWork;
        
        public LabService(IUnitOfWork unitOfWork)
        {
            _unitOfWork=unitOfWork;
        }

        public async Task CreateAsync(LabRequestDto lab)
        {
            await _unitOfWork.Repository<Lab>().AddAsync(ToEntity(lab));
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<PagedResponseDto<LabResponseDto>> GetAllAsync(int pageNumber, int pageSize,bool active)
        {
            var result = await _unitOfWork.Repository<Lab>().GetPagedAsync(pageNumber, pageSize, SelectLab(), l =>l.Active==active);

            return new PagedResponseDto<LabResponseDto>
            {
                Items = result.Items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = result.TotalCount
            };
        }

        public async Task<LabResponseDto?> GetByIdAsync(int id)
        {
            Lab? lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(id);
            if (lab == null)
                throw new KeyNotFoundException($"Lab with {id} not found");

            return ToDto(lab);
        }



        public async Task<PagedResponseDto<LabResponseDto>> SearchAsync(LabFilterDto request)
        {
            var specification = new LabSpecification(request);

            var labs = await _unitOfWork.Repository<Lab>()
                .ListAsync(specification,SelectLab());

            var totalCount = await _unitOfWork.Repository<Lab>()
                .CountAsync(specification);

            return new PagedResponseDto<LabResponseDto>
            {
                Items = labs,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = totalCount
            };
        }


        public async Task UpdateAsync(int id, UpdateLabDto update)
        {
            var lab= await _unitOfWork.Repository<Lab>().GetByIdAsync(id);

            if(lab==null)
                throw new KeyNotFoundException($"Lab with {id} not found");

            if (!string.IsNullOrWhiteSpace(update.Name))
                lab.Name = update.Name;

            if (update.Capacity.HasValue)
                lab.Capacity = update.Capacity.Value;


            await _unitOfWork.SaveChangesAsync();

        }


        public async Task SoftDeleteAsync(int id)
        {
            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(id);

            if (lab == null)
                throw new KeyNotFoundException($"Lab with {id} not found");
            lab.Active = false;
            await _unitOfWork.SaveChangesAsync();
        }

        public async  Task RestoreAsync(int id)
        {
            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(id);

            if (lab == null)
                throw new KeyNotFoundException($"Lab with {id} not found");

            lab.Active = true;
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task PermanentDeleteAsync(int id)
        {
            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(id);

            if (lab == null)
                throw new KeyNotFoundException($"Lab with {id} not found");

            _unitOfWork.Repository<Lab>().Delete(lab);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<int> CountAllAsync()
        {
            return await _unitOfWork.Repository<Lab>().CountAsync();
        }
        public async Task<int>CountByStatus(bool status)
        {
            return await _unitOfWork.Repository<Lab>().CountAsync(l => l.Active==status);
        }


        public async Task AddVisitorAsync(int labId, int memberId)
        {
            var specification = new LabSpecification(new LabFilterDto { Id = labId }, l => l.Visitors);
            var lab = await _unitOfWork.Repository<Lab>().GetEntityWithSpecAsync(specification);
            if (lab == null)
                throw new KeyNotFoundException("Lab doesn't exist");

            if(!lab.Active)
                throw new BusinessRuleException("Lab is Inactive");

            var visitor = await _unitOfWork.Repository<Visitor>().FirstOrDefaultAsync(v=>v.MemberId== memberId);
            if (visitor == null)
                throw new KeyNotFoundException("Member doesn't exist");

            if(!visitor.Active)
                throw new BusinessRuleException("Member is Inactive");

            if (lab.Visitors.Any(v => v.MemberId == visitor.MemberId))
                throw new ConflictException("Member already registered in lab");
            lab.Visitors.Add(visitor);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task RemoveVisitorAsync(int labId, int memberId)
        {
            var specification = new LabSpecification(new LabFilterDto { Id = labId }, l => l.Visitors);
            var lab = await _unitOfWork.Repository<Lab>().GetEntityWithSpecAsync(specification);
            if (lab == null)
                throw new KeyNotFoundException("Lab doesn't exist");

            var visitor = await _unitOfWork.Repository<Visitor>().FirstOrDefaultAsync(v => v.MemberId == memberId);
            if (visitor == null)
                throw new KeyNotFoundException("Member doesn't exist");

            if (!lab.Visitors.Any(v => v.MemberId == visitor.MemberId))
                throw new ConflictException("Member isn't registered in lab");
            lab.Visitors.Remove(visitor);
            await _unitOfWork.SaveChangesAsync();
        }

        //Helper Methods

        private Expression<Func<Lab, LabResponseDto>> SelectLab() => lab => new()
        {
            Id = lab.Id,
            Name = lab.Name,
            Capacity = lab.Capacity,
            active = lab.Active
        };


        private Lab ToEntity(LabRequestDto dto)
        {
            Lab lab = new();
            lab.Name = dto.Name;
            lab.Capacity = dto.Capacity;
            return lab;
        }

        private LabResponseDto ToDto(Lab lab)
        {
            LabResponseDto labResponse = new();
            labResponse.Name = lab.Name;
            labResponse.Capacity = lab.Capacity;
            labResponse.Id = lab.Id;
            labResponse.active = lab.Active;
            return labResponse;
        }

    }
}
