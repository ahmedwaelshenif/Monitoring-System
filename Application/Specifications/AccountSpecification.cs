using Application.DTOs.RequestDtos;
using Domain.Entities;
using Domain.Specifications;
using System.Linq.Expressions;

namespace Application.Specifications
{
    public class AccountSpecification : BaseSpecification<DashboardAccount>
    {
        public AccountSpecification(AccountFilterDto dto, params Expression<Func<DashboardAccount, object>>[] includes)
        {
            var normalizedEmail = dto.Email?.Trim().ToUpperInvariant();

            AddCriteria(m =>
                (!dto.Id.HasValue || m.Id == dto.Id.Value) &&
                (string.IsNullOrWhiteSpace(dto.Name) || m.FullName.Contains(dto.Name)) &&
                (string.IsNullOrWhiteSpace(normalizedEmail) || (m.NormalizedEmail != null && m.NormalizedEmail.Contains(normalizedEmail))) &&
                (!dto.IsActive.HasValue || m.IsActive == dto.IsActive.Value) &&
                (!dto.LabId.HasValue || m.Labs.Any(l => l.Id == dto.LabId.Value))
            );

            foreach (var include in includes)
            {
                AddInclude(include);
            }

            AddOrderBy(m => m.Id);

            ApplyPaging(dto.PageNumber, dto.PageSize);
        }
    }
}
