using Application.DTOs.RequestDtos;
using Domain.Entities;
using Domain.Specifications;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace Application.Specifications
{
    public class VisitorSpecification:BaseSpecification<Visitor>
    {
        public VisitorSpecification(VisitorFilterDto dto, params Expression<Func<Visitor, object>>[] includes)
        {
            AddCriteria(m =>
                (!dto.Id.HasValue || m.Id == dto.Id.Value) &&

                (string.IsNullOrWhiteSpace(dto.FullName) ||
                 m.FullName.Contains(dto.FullName)) &&

                (string.IsNullOrWhiteSpace(dto.Email) ||
                 m.Email.Contains(dto.Email)) &&

                (!dto.AcademicYear.HasValue ||
                 m.AcademicYear == dto.AcademicYear.Value) &&


                (!dto.Active.HasValue ||
                 m.Active == dto.Active.Value)&&

                (!dto.MemberId.HasValue ||
                 m.MemberId == dto.MemberId.Value) &&

                 (!dto.labId.HasValue ||
                   m.Labs.Any(l => l.Id == dto.labId.Value))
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

