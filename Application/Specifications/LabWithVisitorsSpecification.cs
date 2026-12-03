using Domain.Entities;
using Domain.Specifications;
using System.Linq.Expressions;

public class LabWithVisitorsSpecification : BaseSpecification<Lab>
{
    public LabWithVisitorsSpecification(int labId, params Expression<Func<Lab, object>>[] includes)
        : base(l => l.Id == labId)
    {
        foreach (var include in includes)
        {
            AddInclude(include);
        }
    }

}