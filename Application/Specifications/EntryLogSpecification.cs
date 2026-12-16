using Application.Common.Time;
using Application.DTOs.RequestDtos;
using Domain.Entities;
using Domain.Specifications;
using System.Linq.Expressions;

namespace Application.Specifications
{
    public class EntryLogSpecification : BaseSpecification<EntryLog>
    {
        public EntryLogSpecification(EntryLogFilterDto filter, params Expression<Func<EntryLog, object>>[] includes)
        {
            var startDate = filter.StartDate.NormalizeToUtc();
            var endDate = filter.EndDate.NormalizeToUtc();

            AddCriteria(e =>
                (!filter.Id.HasValue || e.Id == filter.Id.Value) &&

                (!filter.LabId.HasValue ||
                    e.LabId == filter.LabId.Value) &&

                (!filter.Status.HasValue ||
                    e.Status == filter.Status.Value) &&


                (!filter.MemberId.HasValue ||
                    e.Visitor.MemberId == filter.MemberId.Value) &&

                (!startDate.HasValue ||
                    e.EventTime >= startDate.Value) &&

                (!endDate.HasValue ||
                    e.EventTime <= endDate.Value) &&

                (string.IsNullOrEmpty(filter.FullName) ||
                    e.Visitor.FullName.Contains(filter.FullName)) &&

                (string.IsNullOrEmpty(filter.Email) ||
                    e.Visitor.Email.Contains(filter.Email)) &&

                (!filter.AcademicYear.HasValue ||
                    e.Visitor.AcademicYear == filter.AcademicYear.Value)
            );

            foreach (var include in includes)
            {
                AddInclude(include);
            }

            AddOrderByDescending(e => e.EventTime);

            ApplyPaging(filter.PageNumber, filter.PageSize);
        }
    }
}