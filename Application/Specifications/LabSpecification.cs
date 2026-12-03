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
                 l.Id == dto.Id.Value)
            );
<<<<<<< HEAD
            
            
=======

            foreach (var include in includes)
            {
                AddInclude(include);
            }

>>>>>>> 17250a44956c69ead92d1f3ac50d5654eece8bfd
            AddOrderBy(m => m.Id);

            ApplyPaging(dto.PageNumber, dto.PageSize);
        }
    }
}
