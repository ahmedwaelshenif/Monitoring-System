using DocumentFormat.OpenXml.Wordprocessing;
using Domain.Entities;
using Domain.Specifications;
using System.Linq.Expressions;

namespace Application.Specifications
{
    public class VisitorByLabSpecification : BaseSpecification<Visitor>
    {
        public VisitorByLabSpecification(int labId,int pageNumber, int pageSize, params Expression<Func<Visitor, object>>[] includes)
        {
            AddCriteria(v => v.Labs.Any(l => l.Id == labId));

            foreach (var include in includes)
            {
                AddInclude(include);
            }
            
            ApplyPaging(pageNumber, pageSize);
        }
    }
}