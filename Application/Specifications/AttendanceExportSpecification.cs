using Domain.Entities;
using Domain.Enums;
using Domain.Specifications;
using System.Linq.Expressions;

namespace Application.Specifications
{
    public class AttendanceExportSpecification : BaseSpecification<EntryLog>
    {
        public AttendanceExportSpecification(DateTime fromDate, DateTime toDate, int? labId, params Expression<Func<EntryLog, object>>[] includes)
        {
            AddCriteria(l =>
                l.EventTime >= fromDate &&
                l.EventTime <= toDate &&
                (!labId.HasValue || l.LabId == labId.Value) &&
                l.Status == EntryStatus.Accepted
            );

            foreach (var include in includes)
            {
                AddInclude(include);
            }

            AddOrderBy(l => l.EventTime);
        }
    }
}