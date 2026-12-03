using Application.DTOs.RequestDtos;
using Domain.Entities;
using Domain.Enums;
using Domain.Specifications;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace Application.Specifications
{
    public class LabSpecification : BaseSpecification<Lab>
    {
        public LabSpecification(LabFilterDto dto, params Expression<Func<Lab, object>>[] includes)
        {
            AddCriteria(l =>

                (string.IsNullOrWhiteSpace(dto.Name) ||
                 l.Name.Contains(dto.Name)) &&



                 (!dto.Active.HasValue ||
                 l.Active == dto.Active.Value) &&


                 (!dto.Id.HasValue ||
                 l.Id == dto.Id.Value) &&

                 (!dto.VisitorId.HasValue ||
                 l.Visitors.Any(v => v.Id == dto.VisitorId.Value)) &&

                 (!dto.DashboardAccountId.HasValue ||
                 l.AccessAccounts.Any(a => a.Id == dto.DashboardAccountId.Value))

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
