using Application.DTOs.RequestDtos;
using Domain.Entities;
using Domain.Specifications;
using System.Linq.Expressions;

namespace Application.Specifications
{
    public class CameraSpecification : BaseSpecification<Camera>
    {
        public CameraSpecification(
            CameraFilterDto dto,
            int? accessAccountId = null,
            params Expression<Func<Camera, object>>[] includes)
        {
            AddCriteria(c =>
                (!dto.Id.HasValue || c.Id == dto.Id.Value) &&
                (string.IsNullOrWhiteSpace(dto.Name) || c.Name.Contains(dto.Name)) &&
                (string.IsNullOrWhiteSpace(dto.FrigateName) || c.FrigateName.Contains(dto.FrigateName)) &&
                (!dto.Channel.HasValue || c.Channel == dto.Channel.Value) &&
                (!dto.LabId.HasValue || c.LabId == dto.LabId.Value) &&
                (!dto.IsActive.HasValue || c.IsActive == dto.IsActive.Value) &&
                (!accessAccountId.HasValue || c.Lab.AccessAccounts.Any(a => a.Id == accessAccountId.Value))
            );

            foreach (var include in includes)
            {
                AddInclude(include);
            }

            AddOrderBy(c => c.Id);

            ApplyPaging(dto.PageNumber, dto.PageSize);
        }
    }
}
