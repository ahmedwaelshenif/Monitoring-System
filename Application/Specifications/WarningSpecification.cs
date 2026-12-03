using Application.DTOs.RequestDtos;
using Domain.Entities;
using Domain.Specifications;
using System.Linq.Expressions;

namespace Application.Specifications
{
    public class WarningSpecification : BaseSpecification<Warning>
    {
        public WarningSpecification(WarningFilterDto filter, params Expression<Func<Warning, object>>[] includes)
        {
            AddCriteria(w =>
           (!filter.LabId.HasValue || w.LabId == filter.LabId.Value) &&
           (!filter.Warning.HasValue || w.warning == filter.Warning.Value) &&
           (string.IsNullOrWhiteSpace(filter.LabName) ||
            (w.Lab != null && w.Lab.Name.Contains(filter.LabName)))
        );

            foreach (var include in includes)
            {
                AddInclude(include);
            }

            ApplyPaging(filter.PageNumber, filter.PageSize);
        }
    }
}