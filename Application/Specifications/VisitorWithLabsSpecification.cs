using Domain.Entities;
using Domain.Specifications;
using System.Linq.Expressions;

public class VisitorWithLabsSpecification : BaseSpecification<Visitor>
{
    public VisitorWithLabsSpecification(int visitorId, params Expression<Func<Visitor, object>>[] includes)
        : base(visitor => visitor.Id == visitorId)
    {
        foreach (var include in includes)
        {
            AddInclude(include);
        }
    }
}
